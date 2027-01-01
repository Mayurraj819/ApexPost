using Serilog;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;
using ApexPost.Api.Services;
using ApexPost.Api.Security;
using ApexPost.Api.Errors;
using ApexPost.Api.OpenApi;
using ApexPost.Infrastructure;
using ApexPost.Infrastructure.Delivery;
using Asp.Versioning;
using Microsoft.OpenApi;

if (args is ["--setup-branch-accounts"])
{
    Environment.ExitCode = AccountSetup.Run();
    return;
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSerilog((_, logger) => logger.ReadFrom.Configuration(builder.Configuration)
    .Enrich.WithProperty("MachineName", Environment.MachineName)
    .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName), preserveStaticLogger: true);
var insights = builder.Configuration["ApplicationInsights:ConnectionString"];
if (!string.IsNullOrWhiteSpace(insights))
{
    builder.Services.AddOpenTelemetry()
        .WithTracing(tracing => tracing.AddSource(ShipmentTelemetry.Name))
        .WithMetrics(metrics => metrics.AddMeter(ShipmentTelemetry.Name))
        .UseAzureMonitor(options => options.ConnectionString = insights);
}

builder.Services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.Strict);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.Strict);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ApexPost.Application.Abstractions.Services.ICurrentActor, ApexPost.Api.Services.ApiCurrentActor>();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context => context.ProblemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddCourierSecurity(builder.Configuration);
builder.Services.AddSingleton<BranchAccounts>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("branch-login", context =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "local",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
            }));
});
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
}).AddMvc().AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});
// Exactly one generator: Microsoft.AspNetCore.OpenApi. Swagger UI only renders its documents.
builder.Services.AddOpenApi("v1", options =>
{
    options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
    options.ShouldInclude = description => description.GroupName == "v1";
    options.AddOperationTransformer((operation, context, ct) =>
    {
        operation.Deprecated = true;
        return Task.CompletedTask;
    });
    options.AddDocumentTransformer<LogisticsDocumentTransformer>();
});
builder.Services.AddOpenApi("v2", options =>
{
    options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
    options.ShouldInclude = description => description.GroupName == "v2";
    options.AddDocumentTransformer<LogisticsDocumentTransformer>();
});
var connection = builder.Configuration.GetConnectionString("ApexPost") ?? throw new InvalidOperationException("Configure ConnectionStrings:ApexPost in ApexPost.Api user-secrets.");
builder.Services.AddInfrastructure(connection);
builder.Services.AddShipmentApiServices();
var app = builder.Build();
app.UseSerilogRequestLogging(options =>
{
    options.Logger = app.Services.GetRequiredService<Serilog.ILogger>();
    options.MessageTemplate = "HTTP {RequestMethod} {Route} returned {StatusCode} in {Elapsed:0.000} ms";
    options.GetMessageTemplateProperties = (context, _, elapsed, status) =>
    [
        new Serilog.Events.LogEventProperty("RequestMethod", new Serilog.Events.ScalarValue(context.Request.Method)),
        new Serilog.Events.LogEventProperty("StatusCode", new Serilog.Events.ScalarValue(status)),
        new Serilog.Events.LogEventProperty("Elapsed", new Serilog.Events.ScalarValue(elapsed))
    ];
    options.EnrichDiagnosticContext = (diagnostics, context) =>
    {
        diagnostics.Set("Route", (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "(unmatched)");
        diagnostics.Set("CorrelationId", Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier);
        diagnostics.Set("ActorId", context.User.FindFirstValue("sub") ?? "anonymous");
    };
});
app.UseExceptionHandler();
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    await next(context);
});
app.UseStatusCodePages(async status =>
{
    var problems = status.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
    await problems.WriteAsync(new ProblemDetailsContext { HttpContext = status.HttpContext, ProblemDetails = new Microsoft.AspNetCore.Mvc.ProblemDetails { Status = status.HttpContext.Response.StatusCode, Title = Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status.HttpContext.Response.StatusCode) } });
});
if (!app.Environment.IsDevelopment())
    app.UseHsts();
app.UseHttpsRedirection();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.RoutePrefix = "swagger";
        options.SwaggerEndpoint("/openapi/v1.json", "v1 (deprecated)");
        options.SwaggerEndpoint("/openapi/v2.json", "v2");
    });
}

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<IdempotencyMiddleware>();
app.MapPost("/api/intakes", IntakeEndpoints.Create).RequireAuthorization().ExcludeFromDescription();
app.MapGet("/api/branches", () =>
    Results.Stream(typeof(ApiProgram).Assembly.GetManifestResourceStream("ApexPost.BranchLocations.json")!, "application/json"))
    .RequireAuthorization().ExcludeFromDescription();
// Keep the versioned shipment OpenAPI snapshot stable. Auth uses a partial typed client.
app.MapPost("/api/v2/auth/login", BranchAccounts.Login)
    .AllowAnonymous().RequireRateLimiting("branch-login").ExcludeFromDescription();
app.MapGet("/api/admin/session", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    var expiration = context.User.FindFirstValue("exp");
    return long.TryParse(expiration, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
        && seconds is > 0 and <= 253402300799L
        ? Results.Ok(new { ExpiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(seconds) })
        : Results.Unauthorized();
}).RequireAuthorization(policy => policy.RequireRole("Admin"));
app.MapControllers();
app.Run();
/// <summary>API application entry point for integration tests.</summary>
public partial class ApiProgram;
