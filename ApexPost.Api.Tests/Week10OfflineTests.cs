using System.Security.Claims;
using System.Text;
using ApexPost.Api.Services;
using ApexPost.Application.Delivery;
using ApexPost.Application.Exceptions;
using ApexPost.Domain.Delivery;
using ApexPost.Infrastructure.Delivery;
using ApexPost.Infrastructure.Persistence;
using ApexPost.Infrastructure.Persistence.Entities;
using ApexPost.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ApexPost.Api.Tests;

[Trait("Category", "SqlServer")]
public sealed class Week10OfflineTests
{
    [DeliverySqlFact]
    public async Task Two_requests_with_same_key_write_one_intake_and_replay_first_response()
    {
        await using var database = await SqlTestDatabase.CreateAsync();
        var key = Guid.NewGuid();
        var device = Guid.NewGuid();
        // Two independently scoped DbContexts exercise SQL locking, not an in-memory lock.
        async Task<string> Send()
        {
            await using var db = database.CreateContext();
            var context = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "COURIER-01")], "test"))
            };
            context.Request.Method = HttpMethods.Post;
            context.Request.Path = "/api/intakes";
            context.Request.Headers["Idempotency-Key"] = key.ToString("D");
            context.Request.Headers["X-Device-Id"] = device.ToString("D");
            context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("{\"trackingNumber\":\"APX-11111111\"}"));
            using var body = new MemoryStream();
            context.Response.Body = body;
            var middleware = new IdempotencyMiddleware(async c =>
            {
                var intake = new CounterIntake
                {
                    Id = Guid.NewGuid(), IdempotencyKey = key, DeviceId = device,
                    TrackingNumber = "APX-11111111", Condition = "Good", CapturedAt = DateTimeOffset.UtcNow
                };
                db.Add(intake);
                await db.SaveChangesAsync();
                c.Response.StatusCode = 201;
                await c.Response.WriteAsync(intake.Id.ToString("D"));
            });
            await middleware.InvokeAsync(context, db);
            Assert.Equal(201, context.Response.StatusCode);
            return Encoding.UTF8.GetString(body.ToArray());
        }

        var pair = await Task.WhenAll(Send(), Send());
        Assert.Equal(pair[0], pair[1]);
        await using var verify = database.CreateContext();
        Assert.Equal(1, await verify.Set<CounterIntake>().CountAsync(x => x.IdempotencyKey == key));
        Assert.Equal(1, await verify.Set<IdempotencyKey>().CountAsync(x => x.Id == key && x.DeviceId == device));
    }

    [DeliverySqlFact]
    public async Task Stale_shipment_row_version_is_rejected()
    {
        await using var database = await SqlTestDatabase.CreateAsync();
        await using var db = database.CreateContext();
        var service = new ShipmentApiService(db, new EfUnitOfWork(db));
        var created = await service.CreateAsync("APX-55555555", new ShipmentDetails(1, "Fictional",
            "9000000000", "Demo street", "Pune"), default);
        Assert.False(string.IsNullOrEmpty(created.RowVersion));
        await service.ChangeStatusWithVersionAsync(created.TrackingNumber, DeliveryStatus.PickedUp, created.RowVersion!, default);

        await using var other = database.CreateContext();
        var stale = new ShipmentApiService(other, new EfUnitOfWork(other));
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() =>
            stale.ChangeStatusWithVersionAsync(created.TrackingNumber, DeliveryStatus.PickedUp, created.RowVersion!, default));
        Assert.Equal(DeliveryStatus.PickedUp, (await stale.GetAsync(created.TrackingNumber, default)).Status);
    }
}
