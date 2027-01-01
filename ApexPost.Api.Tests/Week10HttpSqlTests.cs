using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using ApexPost.Client;
using ApexPost.Infrastructure.Persistence.Entities;
using ApexPost.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ApexPost.Api.Tests;

[Trait("Category", "SqlServer")]
public sealed class Week10HttpSqlTests
{
    [DeliverySqlFact]
    public async Task Authenticated_intake_replay_and_status_conflict_are_verified_through_http()
    {
        await using var database = await SqlTestDatabase.CreateAsync();
        var password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var passwordHash = new PasswordHasher<string>().HashPassword("COURIER-01", password);
        await using var factory = new SqlApiFactory(database.ConnectionString, passwordHash);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        var session = await new ApexPostClient(client).LoginAsync("COURIER-01", password);
        client.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        var tracking = "APX-10010001";
        var device = Guid.NewGuid();
        var creationKey = Guid.NewGuid();

        async Task<HttpResponseMessage> Send(HttpMethod method, string path, Guid key, object data, string? version = null)
        {
            using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(data) };
            request.Headers.Add("Idempotency-Key", key.ToString("D"));
            request.Headers.Add("X-Device-Id", device.ToString("D"));
            if (version is not null) request.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
            return await client.SendAsync(request);
        }

        using var create = await Send(HttpMethod.Post, "/api/v2/shipments", creationKey, TransportTests.Create(tracking));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var createdBody = await create.Content.ReadFromJsonAsync<JsonElement>();
        var originalVersion = createdBody.GetProperty("rowVersion").GetString();
        Assert.False(string.IsNullOrEmpty(originalVersion));

        using var createReplay = await Send(HttpMethod.Post, "/api/v2/shipments", creationKey, TransportTests.Create(tracking));
        Assert.Equal(HttpStatusCode.Created, createReplay.StatusCode);
        Assert.Equal(await create.Content.ReadAsStringAsync(), await createReplay.Content.ReadAsStringAsync());
        using var changedRequest = await Send(HttpMethod.Post, "/api/v2/shipments", creationKey, TransportTests.Create("APX-10010002"));
        Assert.Equal(HttpStatusCode.Conflict, changedRequest.StatusCode);

        // Persist five independent changes and replay each with its original key.
        var keys = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
        var time = DateTimeOffset.UtcNow.AddMinutes(-1);
        foreach (var key in keys)
        {
            var intake = new { trackingNumber = tracking, condition = "Good", notes = "Fictional automated verification",
                latitude = 18.52, longitude = 73.85, accuracy = 10.0, capturedAt = time };
            using var first = await Send(HttpMethod.Post, "/api/intakes", key, intake);
            using var repeated = await Send(HttpMethod.Post, "/api/intakes", key, intake);
            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
            Assert.Equal(HttpStatusCode.Created, repeated.StatusCode);
            Assert.Equal(await first.Content.ReadAsStringAsync(), await repeated.Content.ReadAsStringAsync());
        }
        using var invalid = await Send(HttpMethod.Post, "/api/intakes", Guid.NewGuid(), new
        {
            trackingNumber = tracking, condition = "Invalid", capturedAt = time
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        using var status = await Send(HttpMethod.Patch, $"/api/v2/shipments/{tracking}/status", Guid.NewGuid(), new { status = "PickedUp" }, originalVersion);
        Assert.Equal(HttpStatusCode.OK, status.StatusCode);
        using var conflict = await Send(HttpMethod.Patch, $"/api/v2/shipments/{tracking}/status", Guid.NewGuid(), new { status = "InTransit" }, originalVersion);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        var server = (await conflict.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("current");
        Assert.Equal("PickedUp", server.GetProperty("status").GetString());
        Assert.NotEqual(originalVersion, server.GetProperty("rowVersion").GetString());

        await using var verify = database.CreateContext();
        Assert.Equal(5, await verify.Set<CounterIntake>().CountAsync(i => keys.Contains(i.IdempotencyKey) && i.DeviceId == device));
        Assert.Equal(5, await verify.Set<IdempotencyKey>().CountAsync(i => keys.Contains(i.Id) && i.DeviceId == device));
        Assert.Equal(1, await verify.Set<ApexPost.Domain.Delivery.TrackedShipment>().CountAsync(s => s.TrackingNumber == tracking));
    }

    private sealed class SqlApiFactory(string connection, string passwordHash) : WebApplicationFactory<ApiProgram>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:ApexPost"] = connection,
                ["BranchLogin:SigningKey"] = Convert.ToBase64String(SecurityTokens.Key),
                ["BranchLogin:CourierHash"] = passwordHash,
                ["Jwt:Issuer"] = SecurityTokens.Issuer,
                ["Jwt:Audience"] = SecurityTokens.Audience
            };
            foreach (var (key, value) in settings) builder.UseSetting(key, value);
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(settings));
        }
    }
}
