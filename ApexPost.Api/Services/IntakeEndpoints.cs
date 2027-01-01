using System.ComponentModel.DataAnnotations;
using ApexPost.Domain.Delivery;
using ApexPost.Infrastructure.Persistence;
using ApexPost.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ApexPost.Api.Services;

public sealed record IntakeRequest(string TrackingNumber, string Condition, string? Notes,
    double? Latitude, double? Longitude, double? Accuracy, DateTimeOffset CapturedAt);

public static class IntakeEndpoints
{
    public static async Task<IResult> Create(IntakeRequest input, HttpContext context, ApexPostDbContext db, CancellationToken ct)
    {
        if (!Guid.TryParse(context.Request.Headers["Idempotency-Key"].ToString(), out var key) ||
            !Guid.TryParse(context.Request.Headers["X-Device-Id"].ToString(), out var device))
            return Results.Problem(statusCode: 400, detail: "Valid idempotency and device IDs are required.");
        if (input.TrackingNumber is null || !System.Text.RegularExpressions.Regex.IsMatch(input.TrackingNumber, @"\AAPX-[0-9]{8}\z") ||
            input.Condition is not ("Good" or "Damaged" or "Wet" or "Opened") ||
            input.Notes?.Length > 2000 || input.CapturedAt == default ||
            input.CapturedAt > DateTimeOffset.UtcNow.AddMinutes(5) ||
            (input.Latitude.HasValue != input.Longitude.HasValue) ||
            input.Latitude is < -90 or > 90 || input.Longitude is < -180 or > 180 || input.Accuracy is < 0)
            return Results.Problem(statusCode: 400, detail: "Check intake tracking number, condition, notes, capture time and coordinates.");
        if (!await db.Set<TrackedShipment>().AnyAsync(s => s.TrackingNumber == input.TrackingNumber, ct))
            return Results.Problem(statusCode: 400, detail: "Shipment does not exist.");
        var item = new CounterIntake
        {
            Id = Guid.NewGuid(), IdempotencyKey = key, DeviceId = device,
            TrackingNumber = input.TrackingNumber, Condition = input.Condition, Notes = input.Notes ?? "",
            Latitude = input.Latitude, Longitude = input.Longitude, Accuracy = input.Accuracy, CapturedAt = input.CapturedAt
        };
        db.Add(item);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/intakes/{item.Id}", new { item.Id, item.TrackingNumber });
    }
}
