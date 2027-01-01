using ApexPost.Branch;
using ApexPost.Client;

namespace ApexPost.Branch.Persistence.Tests;

// These tests use the actual production repository and Couchbase Lite native
// database in unique temporary directories. Only UI dispatch is replaced.
public sealed class CouchbaseRepositoryTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "APX-Week10-" + Guid.NewGuid().ToString("N"));
    private CouchbaseDatabase Open()
    {
        Directory.CreateDirectory(directory);
        return new CouchbaseDatabase(directory, work => work());
    }

    private static ShipmentV2 Shipment(string tracking, DeliveryStatus status = DeliveryStatus.Created, string? version = "row-v1") => new()
    {
        TrackingNumber = tracking, WeightKg = 2.5, Status = status, RowVersion = version,
        Recipient = new() { Name = "Fictional recipient", Address = "Fictional address", City = "Pune", Phone = "9000000000" }
    };

    [Fact]
    public void Five_queued_creates_and_five_intakes_survive_database_close_and_reopen()
    {
        using (var db = Open())
        {
            var repository = new BranchRepository(db);
            for (var i = 0; i < 5; i++)
            {
                var tracking = $"APX-{i + 100:00000000}";
                var change = new PendingChange(Guid.NewGuid(), "COURIER-01", "Create", tracking, "opaque-test-payload", DateTimeOffset.UtcNow.AddSeconds(i));
                repository.Queue(change, Shipment(tracking, version: null));
                repository.Queue(new PendingChange(Guid.NewGuid(), "COURIER-01", "Intake", tracking, "opaque-intake", DateTimeOffset.UtcNow.AddSeconds(i + 10)),
                    intake: new IntakeRecord(tracking, "Good", "Fictional", "", DateTimeOffset.UtcNow, null));
            }
            Assert.Equal(10, repository.Outbox().Count);
        }

        using (var db = Open())
        {
            var repository = new BranchRepository(db);
            Assert.Equal(5, repository.Shipments().Count);
            Assert.Equal(5, repository.Intakes().Count);
            Assert.Equal(10, repository.Outbox().Count);
            Assert.Equal(10, repository.Outbox().Select(x => x.Id).Distinct().Count());
            Assert.Equal(repository.Outbox().OrderBy(x => x.CreatedAt).Select(x => x.Id), repository.Outbox().Select(x => x.Id));
            Assert.All(repository.Shipments(), row =>
            {
                Assert.Empty(row.Recipient.Phone);
                Assert.Empty(row.Recipient.Address);
                Assert.Equal("Recipient hidden offline", row.Recipient.Name);
            });
            foreach (var pending in repository.Outbox()) repository.Complete(pending, null);
            Assert.Empty(repository.Outbox());
        }

        using (var db = Open())
        {
            var repository = new BranchRepository(db);
            Assert.Empty(repository.Outbox());
            Assert.Equal(5, repository.Intakes().Count);
        }
    }

    [Fact]
    public void Pending_local_status_is_retained_and_conflict_replacement_uses_new_id()
    {
        using var db = Open();
        var repository = new BranchRepository(db);
        const string tracking = "APX-00000100";
        repository.SaveCache(Shipment(tracking));
        var pending = new PendingChange(Guid.NewGuid(), "COURIER-01", "Status", tracking, "opaque-test", DateTimeOffset.UtcNow,
            RowVersion: "row-v1", LocalStatus: "PickedUp");
        repository.Queue(pending, Shipment(tracking, DeliveryStatus.PickedUp));
        repository.SaveCache(Shipment(tracking)); // API refresh cannot overwrite pending local status
        Assert.Equal(DeliveryStatus.PickedUp, repository.Shipment(tracking)!.Status);
        var server = Shipment(tracking, DeliveryStatus.InTransit, "row-v2");
        repository.SaveChange(pending with { State = "Conflict", ServerVersion = server, LastError = "Conflict" });
        var conflict = Assert.Single(repository.Outbox());
        Assert.Equal("row-v2", conflict.ServerVersion!.RowVersion);
        Assert.Empty(conflict.ServerVersion.Recipient.Phone);
        var replacement = pending with { Id = Guid.NewGuid(), RowVersion = "row-v2", CreatedAt = DateTimeOffset.UtcNow };
        repository.ReplaceConflict(conflict, replacement);
        Assert.Equal(replacement.Id, Assert.Single(repository.Outbox()).Id);
        repository.Complete(replacement, server);
        Assert.Empty(repository.Outbox());
        Assert.Equal("row-v2", repository.Shipment(tracking)!.RowVersion);
    }

    [Fact]
    public async Task Notification_changes_are_observed_and_last_fifty_persist()
    {
        using (var db = Open())
        {
            var repository = new BranchRepository(db);
            var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var listener = repository.WatchNotifications(() => changed.TrySetResult());
            var start = DateTimeOffset.UtcNow.AddMinutes(-10);
            for (var i = 0; i < 55; i++) repository.SaveNotification(new BranchNotification($"message-{i}", "Test", "Fictional message", null, start.AddSeconds(i)));
            await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(50, repository.Notifications().Count);
            Assert.Equal("message-54", repository.Notifications()[0].Id);
            Assert.DoesNotContain(repository.Notifications(), x => x.Id == "message-0");
            repository.SaveNotification(new BranchNotification("message-54", "Duplicate", "", null, start));
            Assert.Equal(50, repository.Notifications().Count);
            repository.MarkNotificationRead("message-54");
            Assert.True(repository.Notifications()[0].Read);
            repository.MarkNotificationsRead();
            Assert.All(repository.Notifications(), x => Assert.True(x.Read));
        }
        using (var db = Open())
        {
            var repository = new BranchRepository(db);
            Assert.Equal(50, repository.Notifications().Count);
            Assert.All(repository.Notifications(), x => Assert.True(x.Read));
            repository.ClearNotifications();
            Assert.Empty(repository.Notifications());
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
    }
}
