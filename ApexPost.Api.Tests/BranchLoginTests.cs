using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using ApexPost.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace ApexPost.Api.Tests;

public sealed class BranchLoginTests
{
    private const string Login = "/api/v2/auth/login";
    private readonly string admin = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    private readonly string courier = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private HttpClient Create(ApiFactory factory)
    {
        var hasher = new PasswordHasher<string>();
        return factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["BranchLogin:AdminHash"] = hasher.HashPassword("ADMIN-DEMO", admin),
                ["BranchLogin:CourierHash"] = hasher.HashPassword("COURIER-01", courier)
            }))).CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
            });
    }

    [Theory]
    [InlineData("admin-demo", "Admin", HttpStatusCode.OK)]
    [InlineData("COURIER-01", "Courier", HttpStatusCode.Forbidden)]
    public async Task Server_assigns_the_role_and_enforces_it(string username, string expected, HttpStatusCode status)
    {
        await using var factory = new ApiFactory(authenticate: false);
        using var http = Create(factory);
        var session = await new ApexPostClient(http).LoginAsync(username, expected == "Admin" ? admin : courier);
        Assert.Equal(expected, session.Role);
        Assert.Equal(username.ToUpperInvariant(), session.Username);
        Assert.InRange(session.ExpiresAtUtc, DateTimeOffset.UtcNow.AddMinutes(14), DateTimeOffset.UtcNow.AddMinutes(16));
        http.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/v2/shipments")).StatusCode);
        Assert.Equal(status, (await http.GetAsync("/api/admin/session")).StatusCode);
    }

    [Fact]
    public async Task Unknown_user_and_wrong_password_return_the_same_error()
    {
        await using var factory = new ApiFactory(authenticate: false);
        using var http = Create(factory);
        foreach (var username in new[] { "UNKNOWN", "ADMIN-DEMO" })
        {
            using var response = await http.PostAsJsonAsync(Login, new { username, password = courier });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.True(response.Headers.CacheControl?.NoStore == true);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("Incorrect username or password.", body);
            Assert.DoesNotContain(courier, body);
            Assert.DoesNotContain("accessToken", body);
        }
    }

    [Fact]
    public async Task Login_does_not_accept_role_or_legacy_bootstrap_flow()
    {
        await using var factory = new ApiFactory(authenticate: false);
        using var http = Create(factory);
        var request = new { username = "COURIER-01", password = courier, role = "Admin" };
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync(Login, request)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsJsonAsync("/dev/token", new { })).StatusCode);
    }

    [Fact]
    public async Task Login_limit_returns_429_after_ten_requests()
    {
        await using var factory = new ApiFactory(authenticate: false);
        using var http = Create(factory);
        for (var i = 0; i < 11; i++)
        {
            using var response = await http.PostAsJsonAsync(Login, new { username = "", password = "" });
            Assert.Equal(i < 10 ? HttpStatusCode.BadRequest : HttpStatusCode.TooManyRequests, response.StatusCode);
        }
    }
}
