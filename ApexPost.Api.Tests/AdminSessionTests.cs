using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace ApexPost.Api.Tests;

public sealed class AdminSessionTests
{
    [Theory]
    [InlineData(null, false, HttpStatusCode.Unauthorized)]
    [InlineData("Admin", true, HttpStatusCode.Unauthorized)]
    [InlineData("Courier", false, HttpStatusCode.Forbidden)]
    [InlineData("Admin", false, HttpStatusCode.OK)]
    public async Task Session_requires_an_authenticated_admin(string? role, bool expired, HttpStatusCode expected)
    {
        await using var factory = new ApiFactory(authenticate: false);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        if (role is not null)
            client.DefaultRequestHeaders.Authorization = new("Bearer", SecurityTokens.Create(role, expired));

        using var response = await client.GetAsync("/api/admin/session");
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        if (expected == HttpStatusCode.OK)
        {
            Assert.True(response.Headers.CacheControl?.NoStore);
            var session = await response.Content.ReadFromJsonAsync<Session>();
            Assert.NotNull(session);
            Assert.True(session.ExpiresAtUtc > DateTimeOffset.UtcNow);
        }
    }

    [Fact]
    public async Task Unexpected_failure_in_development_does_not_return_exception_information()
    {
        await using var factory = new ApiFactory(explode: true);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync("/api/v2/shipments/APX-12345678");
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("INTERNAL-SECRET-DETAIL", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Request_log_omits_credentials_personal_data_and_raw_urls()
    {
        var directory = Directory.CreateTempSubdirectory("apexpost-log-test-");
        var token = SecurityTokens.Create("Admin");
        const string traceId = "4bf92f3577b34da6a3ce929d0e0e4736";
        try
        {
            await using (var factory = new ApiFactory(authenticate: false).WithWebHostBuilder(builder =>
                builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Serilog:WriteTo:1:Args:path"] = Path.Combine(directory.FullName, "api-.log")
                }))))
            {
                using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
                client.DefaultRequestHeaders.Authorization = new("Bearer", token);
                client.DefaultRequestHeaders.Add("X-Api-Key", "fictional-key-marker");
                client.DefaultRequestHeaders.Add("traceparent", $"00-{traceId}-00f067aa0ba902b7-01");
                using var created = await client.PostAsJsonAsync("/api/v2/shipments?debug=fictional-query-marker", new
                {
                    trackingNumber = "APX-12345678",
                    weightKg = 1.25m,
                    recipientName = "Fictional Recipient Marker",
                    recipientPhone = "5550101000",
                    address = "Fictional Street",
                    city = "Pune"
                });
                Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            }

            var log = await File.ReadAllTextAsync(Assert.Single(directory.GetFiles("api-*.log")).FullName);
            var events = log.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(line))
                .ToArray();
            Assert.Contains(events, entry => entry.GetProperty("Properties").TryGetProperty("StatusCode", out var code)
                && code.TryGetInt32(out var number) && number == 201);
            Assert.Contains(traceId, log);
            Assert.DoesNotContain(token, log);
            Assert.DoesNotContain("fictional-key-marker", log);
            Assert.DoesNotContain("fictional-query-marker", log);
            Assert.DoesNotContain("Fictional Recipient Marker", log);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed record Session(DateTimeOffset ExpiresAtUtc);
}
