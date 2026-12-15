using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using ApexPost.Admin;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace ApexPost.Api.Tests;

public sealed class AdminPanelTests
{
    private static readonly int[] RedirectStatusCodes = [302, 303];

    [Fact]
    public async Task Protected_pages_and_shipment_actions_use_the_verified_admin_session()
    {
        var backend = new FakeApi();
        await using var factory = new AdminFactory(backend);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var protection = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, protection.StatusCode);
        Assert.StartsWith("/login", protection.Headers.Location!.PathAndQuery);

        var loginPage = await client.GetStringAsync("/login");
        using var login = await PostAsync(client, "/login", loginPage, "admin-login", ("Input.Token", "fictional-token"));
        Assert.Contains((int)login.StatusCode, RedirectStatusCodes);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"), value => value.StartsWith("__Host-ApexPostAdmin="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fictional-token", cookie);

        var list = await client.GetStringAsync("/");
        Assert.Contains("APX-12345678", list);
        var details = await client.GetStringAsync("/shipments/APX-12345678");
        Assert.Contains("Pickup", details);
        Assert.DoesNotContain("<img onerror=", details);
        Assert.Contains("&lt;img", details);

        var creationPage = await client.GetStringAsync("/shipments/new");
        var fields = new (string, string)[]
        {
            ("Input.TrackingNumber", "APX-12345678"), ("Input.WeightKg", "1.25"), ("Input.RecipientName", "Demo"),
            ("Input.RecipientPhone", "1234567890"), ("Input.Address", "Fictional Street"), ("Input.City", "Pune")
        };
        using var create = await PostAsync(client, "/shipments/new", creationPage, "save-shipment", fields);
        Assert.Contains((int)create.StatusCode, RedirectStatusCodes);
        using var update = await PostAsync(client, "/shipments/APX-12345678", details, "save-shipment", fields);
        Assert.Contains((int)update.StatusCode, RedirectStatusCodes);
        using var delete = await PostAsync(client, "/shipments/APX-12345678", details, "delete-shipment");
        Assert.Contains((int)delete.StatusCode, RedirectStatusCodes);
        Assert.Equal(new[] { "POST", "PUT", "DELETE" }, backend.Writes);

        using var logout = await PostAsync(client, "/", list, "logout");
        Assert.Contains((int)logout.StatusCode, RedirectStatusCodes);
        using var afterLogout = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, afterLogout.StatusCode);
    }

    [Fact]
    public async Task Api_unauthorized_clears_a_previously_verified_session()
    {
        var backend = new FakeApi();
        await using var factory = new AdminFactory(backend);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var login = await PostAsync(client, "/login", await client.GetStringAsync("/login"), "admin-login", ("Input.Token", "fictional-token"));
        backend.Deny = true;
        using var expired = await client.GetAsync("/");
        Assert.Contains((int)expired.StatusCode, RedirectStatusCodes);
        Assert.Contains("expired=true", expired.Headers.Location!.OriginalString);
        backend.Deny = false;
        using var afterExpiry = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, afterExpiry.StatusCode);
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, string html, string handler,
        params (string Name, string Value)[] fields)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"");
        Assert.True(match.Success, "Expected a framework-generated antiforgery token.");
        using var form = new FormUrlEncodedContent(fields.Select(field => KeyValuePair.Create(field.Name, field.Value))
            .Append(KeyValuePair.Create("_handler", handler))
            .Append(KeyValuePair.Create("__RequestVerificationToken", WebUtility.HtmlDecode(match.Groups[1].Value))));
        return await client.PostAsync(path, form);
    }

    private sealed class AdminFactory(FakeApi backend) : WebApplicationFactory<AdminProgram>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.ConfigureServices(services => services.AddHttpClient<AdminApi>().ConfigurePrimaryHttpMessageHandler(() => backend));
    }

    private sealed class FakeApi : HttpMessageHandler
    {
        private const string Shipment = """
            {"trackingNumber":"APX-12345678","weightKg":1.25,"status":"Created","recipient":{"name":"Demo","phone":"1234567890","address":"Fictional Street","city":"Pune"}}
            """;
        public List<string> Writes { get; } = [];
        public bool Deny { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("fictional-token", request.Headers.Authorization?.Parameter);
            var path = request.RequestUri!.AbsolutePath;
            if (Deny)
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));

            if (request.Method != HttpMethod.Get)
            {
                Writes.Add(request.Method.Method);
                return Task.FromResult(request.Method == HttpMethod.Delete ? new HttpResponseMessage(HttpStatusCode.NoContent) : Json(Shipment));
            }

            var response = path switch
            {
                "/api/admin/session" => Json(JsonSerializer.Serialize(new { expiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(5) })),
                "/api/v2/shipments" => Json("{\"items\":[" + Shipment + "],\"page\":1,\"pageSize\":20,\"totalCount\":1}"),
                "/api/v2/shipments/APX-12345678" => Json(Shipment),
                "/api/v2/shipments/APX-12345678/scans" => Json("""
                    [{"scanType":"Pickup","courierId":"DEMO","location":"Pune","scannedAtUtc":"2026-01-01T00:00:00Z","notes":"<img onerror=demo>"}]
                    """),
                _ => throw new InvalidOperationException("Unexpected API path.")
            };
            return Task.FromResult(response);
        }

        private static HttpResponseMessage Json(string content) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(content, System.Text.Encoding.UTF8, "application/json")
        };
    }
}
