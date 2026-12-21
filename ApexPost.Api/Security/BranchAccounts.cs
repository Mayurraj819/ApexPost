using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace ApexPost.Api.Security;

// Accept credentials only. Reject client-supplied roles and other unexpected fields.
internal sealed class LoginCredentials
{
    [JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? Extra { get; init; }
    public string? Username { get; init; }
    public string? Password { get; init; }
}

internal sealed record BranchAccount(string Username, string Role, string PasswordHash);

internal sealed class BranchAccounts
{
    private readonly IConfiguration config;
    private readonly PasswordHasher<string> hasher = new();
    private readonly BranchAccount[] accounts;
    private readonly string dummyHash;

    internal const string Admin = "ADMIN-DEMO";
    internal const string Courier = "COURIER-01";

    public BranchAccounts(IConfiguration configuration)
    {
        config = configuration;
        accounts = [
            new(Admin, "Admin", config["BranchLogin:AdminHash"] ?? ""),
            new(Courier, "Courier", config["BranchLogin:CourierHash"] ?? "")
        ];
        dummyHash = hasher.HashPassword("unknown", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
    }

    internal static IResult Login(LoginCredentials input, HttpContext context,
        BranchAccounts store, IWebHostEnvironment environment)
    {
        context.Response.Headers.CacheControl = "no-store";
        var localDebug = environment.IsDevelopment() &&
            store.config.GetValue<bool>("BranchLogin:AllowLocalHttp") &&
            context.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip);
        if (!context.Request.IsHttps && !localDebug)
            return Results.Problem(statusCode: 403, detail: "HTTPS required.");

        if (input.Extra is { Count: > 0 })
            return Results.Problem(statusCode: 400, detail: "Only username and password are accepted.");
        if (string.IsNullOrWhiteSpace(input.Username) || input.Username.Length > 100 ||
            string.IsNullOrEmpty(input.Password) || input.Password.Length > 256)
            return Results.Problem(statusCode: 400, detail: "Enter a username and password.");

        var account = store.accounts.FirstOrDefault(a =>
            string.Equals(a.Username, input.Username.Trim(), StringComparison.OrdinalIgnoreCase));
        var configured = !string.IsNullOrWhiteSpace(account?.PasswordHash);
        var hash = configured ? account!.PasswordHash : store.dummyHash;
        var result = store.hasher.VerifyHashedPassword(account?.Username ?? "unknown", hash, input.Password);
        if (!configured || account is null || result == PasswordVerificationResult.Failed)
            return Results.Problem(statusCode: 401, detail: "Incorrect username or password.");

        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(15);
        Claim[] claims = [
            new("sub", account.Username), new("courierId", account.Username),
            new("role", account.Role), new("jti", Guid.NewGuid().ToString("N"))
        ];
        var jwt = new JwtSecurityToken(
            store.config["Jwt:Issuer"] ?? "ApexPostDevelopment",
            store.config["Jwt:Audience"] ?? "ApexPostCourier",
            claims, now.UtcDateTime, expires.UtcDateTime,
            new SigningCredentials(ApiSecurity.SigningKey(store.config), SecurityAlgorithms.HmacSha256));
        return Results.Ok(new
        {
            account.Username, account.Role, AccessToken = new JwtSecurityTokenHandler().WriteToken(jwt),
            ExpiresAtUtc = expires
        });
    }
}
