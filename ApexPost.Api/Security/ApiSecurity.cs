using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using ApexPost.Api.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ApexPost.Api.Security;
internal static class ApiSecurity
{
    internal static void AddCourierSecurity(this IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<CourierOwnershipFilter>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = config["Jwt:Issuer"] ?? "ApexPostDevelopment",
                ValidateAudience = true,
                ValidAudience = config["Jwt:Audience"] ?? "ApexPostCourier",
                ValidateLifetime = true,
                RequireExpirationTime = true,
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = SigningKey(config),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.FromSeconds(30),
                RoleClaimType = "role",
                NameClaimType = "sub"
            };
            options.Events = new JwtBearerEvents
            {
                OnChallenge = async c =>
                {
                    c.HandleResponse();
                    c.Response.Headers.WWWAuthenticate = "Bearer";
                    await Problem(c.HttpContext, 401, "A valid, unexpired bearer token is required.");
                },
                OnForbidden = c => Problem(c.HttpContext, 403, "You do not have permission for this operation.")
            };
        }).AddScheme<AuthenticationSchemeOptions, PartnerKeyHandler>("PartnerKey", _ =>
        {
        });
        services.AddAuthorization();
    }

    internal static SymmetricSecurityKey SigningKey(IConfiguration config)
    {
        var bytes = Convert.FromBase64String(config["BranchLogin:SigningKey"] ?? throw new InvalidOperationException("Configure BranchLogin:SigningKey using --setup-branch-accounts."));
        if (bytes.Length < 32)
            throw new InvalidOperationException("JWT signing key requires at least 32 random bytes.");
        return new(bytes);
    }

    internal static bool EqualSecret(string a, string b) => CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(a)), SHA256.HashData(Encoding.UTF8.GetBytes(b)));
    internal static Task Problem(HttpContext c, int status, string detail)
    {
        c.Response.StatusCode = status;
        return c.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext { HttpContext = c, ProblemDetails = new ProblemDetails { Status = status, Title = Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status), Detail = detail, Instance = c.Request.Path } }).AsTask();
    }
}

internal sealed class PartnerKeyHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, IConfiguration config) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var headers = Request.Headers["X-Api-Key"];
        var keys = config.GetSection("Partners:ApiKeys").Get<string[]>() ?? [];
        if (headers.Count != 1 || string.IsNullOrWhiteSpace(headers[0]) || !keys.Any(k => !string.IsNullOrWhiteSpace(k) && ApiSecurity.EqualSecret(headers[0]!, k)))
            return Task.FromResult(AuthenticateResult.Fail("Invalid partner key."));
        var identity = new ClaimsIdentity([new Claim("sub", "partner"), new Claim("role", "Partner")], Scheme.Name, "sub", "role");
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties p)
    {
        Response.Headers.WWWAuthenticate = "ApiKey";
        return ApiSecurity.Problem(Context, 401, "A valid partner X-Api-Key is required.");
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties p) => ApiSecurity.Problem(Context, 403, "Partner access is read-only.");
}

internal sealed class CourierOwnershipFilter : IAsyncActionFilter
{
    public CourierOwnershipFilter()
    {
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext c, ActionExecutionDelegate next)
    {
        var owner = c.HttpContext.User.FindFirstValue("courierId");
        if (string.IsNullOrWhiteSpace(owner) || c.ActionArguments.Values.OfType<List<ScanUploadRequest>>().Any(scans => scans.Any(s => s is not null && !string.Equals(s.CourierId, owner, StringComparison.Ordinal))))
        {
            c.Result = new ForbidResult();
            return;
        }

        await next();
    }
}

