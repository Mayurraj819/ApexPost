using Serilog;
using ApexPost.Infrastructure;
using ApexPost.Web.Configuration;
using ApexPost.Web.Filters;
using ApexPost.Web.Middleware;
using ApexPost.Web.Security;
using ApexPost.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSerilog((_, logger) => logger.ReadFrom.Configuration(builder.Configuration)
    .Enrich.WithProperty("MachineName", Environment.MachineName)
    .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName), preserveStaticLogger: true);
var securitySection = builder.Configuration.GetSection("ApexPost:Security");
var securityOptions = securitySection.Get<WebSecurityOptions>() ?? new WebSecurityOptions();
builder.Services.Configure<WebSecurityOptions>(securitySection);
builder.Services.Configure<DemoAccountOptions>(builder.Configuration.GetSection("ApexPost:DemoAccounts"));
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.AddService<AuditActionFilter>();
    options.Filters.AddService<ValidationActionFilter>();
    options.Filters.AddService<PerformanceActionFilter>();
});
builder.Services.AddScoped<AuditActionFilter>();
builder.Services.AddScoped<ValidationActionFilter>();
builder.Services.AddScoped<PerformanceActionFilter>();
builder.Services.AddScoped<IAuthorizationHandler, SameBranchAuthorizationHandler>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/account/login";
    options.AccessDeniedPath = "/account/denied";
    options.Cookie.Name = "ApexPost.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.Events = new CookieAuthenticationEvents
    {
        OnRedirectToLogin = context =>
        {
            var redirect = context.Request.PathBase + "/account/login?ReturnUrl=" + Uri.EscapeDataString(context.Request.Path + context.Request.QueryString);
            context.Response.Redirect(redirect);
            return Task.CompletedTask;
        },
        OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(WebPolicies.BranchManager, policy => policy.RequireRole("BranchManager", "Administrator"));
    options.AddPolicy(WebPolicies.Administrator, policy => policy.RequireRole("Administrator"));
    options.AddPolicy(WebPolicies.SameBranch, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.AddRequirements(new SameBranchRequirement());
    });
    options.AddPolicy(WebPolicies.BranchManagerOnly, policy => policy.RequireRole("BranchManager", "Administrator"));
});
builder.Services.AddOptions<CorsOptions>().Configure<IConfiguration>((options, configuration) =>
{
    var security = configuration.GetSection("ApexPost:Security").Get<WebSecurityOptions>() ?? new WebSecurityOptions();
    options.AddPolicy("configured", policy =>
    {
        if (security.AllowedCorsOrigins.Length > 0)
        {
            policy.WithOrigins(security.AllowedCorsOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        }
    });
});
builder.Services.AddCors();
//builder.Services.AddCors(options =>
//{
//    options.AddPolicy("configured", policy =>
//    {
//        if (securityOptions.AllowedCorsOrigins.Length > 0)
//        {
//            policy.WithOrigins(securityOptions.AllowedCorsOrigins)
//                .AllowAnyHeader()
//                .AllowAnyMethod()
//                .AllowCredentials();
//        }
//    });
//});
builder.Services.AddOptions<RateLimiterOptions>().Configure<IConfiguration>((options, configuration) =>
{
    var security = configuration.GetSection("ApexPost:Security").Get<WebSecurityOptions>() ?? new WebSecurityOptions();
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("integration", limiter =>
    {
        limiter.PermitLimit = Math.Max(1, security.IntegrationRateLimitPermitLimit);
        limiter.Window = TimeSpan.FromSeconds(Math.Max(1, security.IntegrationRateLimitWindowSeconds));
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
    options.AddFixedWindowLimiter("login", limiter =>
    {
        limiter.PermitLimit = Math.Max(1, security.LoginRateLimitPermitLimit);
        limiter.Window = TimeSpan.FromSeconds(Math.Max(1, security.LoginRateLimitWindowSeconds));
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});
builder.Services.AddRateLimiter(_ =>
{
});
//builder.Services.AddRateLimiter(options =>
//{
//    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
//    options.AddFixedWindowLimiter("integration", limiterOptions =>
//    {
//        limiterOptions.PermitLimit = Math.Max(1, securityOptions.IntegrationRateLimitPermitLimit);
//        limiterOptions.Window = TimeSpan.FromSeconds(Math.Max(1, securityOptions.IntegrationRateLimitWindowSeconds));
//        limiterOptions.QueueLimit = 0;
//        limiterOptions.AutoReplenishment = true;
//    });
//    options.AddFixedWindowLimiter("login", limiterOptions =>
//    {
//        limiterOptions.PermitLimit = Math.Max(1, securityOptions.LoginRateLimitPermitLimit);
//        limiterOptions.Window = TimeSpan.FromSeconds(Math.Max(1, securityOptions.LoginRateLimitWindowSeconds));
//        limiterOptions.QueueLimit = 0;
//        limiterOptions.AutoReplenishment = true;
//    });
//});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ApexPost.Application.Abstractions.Services.ICurrentActor, CurrentActor>();
var connection = builder.Configuration.GetConnectionString("ApexPost") ?? "Server=(localdb)\\MSSQLLocalDB;Database=ApexPostDb;Trusted_Connection=True;TrustServerCertificate=True";
builder.Services.AddInfrastructure(connection);
var app = builder.Build();
if (args.Contains("--seed", StringComparer.OrdinalIgnoreCase))
{
    await using var seedScope = app.Services.CreateAsyncScope();
    var db = seedScope.ServiceProvider.GetRequiredService<ApexPost.Infrastructure.Persistence.ApexPostDbContext>();
    await new ApexPost.Infrastructure.Seeding.ApexPostSeeder(db).SeedAsync();
    return;
}

app.UseMiddleware<CorrelationIdMiddleware>();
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
        diagnostics.Set("CorrelationId", System.Diagnostics.Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier);
        diagnostics.Set("ActorId", context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous");
    };
});
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<MaintenanceModeMiddleware>();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseStaticFiles();
app.UseStatusCodePages(async statusContext =>
{
    var http = statusContext.HttpContext;
    await Results.Problem(statusCode: http.Response.StatusCode, title: "The request could not be completed.", extensions: new Dictionary<string, object?> { { "correlationId", http.TraceIdentifier } }).ExecuteAsync(http);
});
app.UseRouting();
app.UseWhen(context => context.Request.Path.StartsWithSegments("/integration") || context.Request.Path.StartsWithSegments("/admin"), branch =>
{
    branch.UseMiddleware<ApiKeyMiddleware>();
    branch.UseMiddleware<IpAllowlistMiddleware>();
});
app.UseCors("configured");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "ApexPost.Web" })).AllowAnonymous();
app.MapGet("/integration/ping", () => Results.Ok(new { status = "Accepted", service = "ApexPost.Web", correlationId = "available-in-response-header" })).WithMetadata(new RequireApiKeyAttribute()).RequireRateLimiting("integration");
app.MapGet("/admin/health", () => Results.Ok(new { status = "Healthy", service = "ApexPost.Web", scope = "admin" })).WithMetadata(new RequireApiKeyAttribute()).WithMetadata(new RequireAllowedIpAttribute());
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
app.Run();
public partial class Program;
