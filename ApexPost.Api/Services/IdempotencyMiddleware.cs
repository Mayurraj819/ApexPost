using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ApexPost.Infrastructure.Persistence;
using ApexPost.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ApexPost.Api.Services;

// Only authenticated, explicitly keyed operations participate. The SQL lock and
// response receipt are committed in the same transaction as the business write.
/// <summary>Atomically stores and replays successful authenticated keyed writes.</summary>
public sealed class IdempotencyMiddleware(RequestDelegate next)
{
    /// <summary>Validates the operation identity and runs the endpoint under a SQL transaction.</summary>
    public async Task InvokeAsync(HttpContext context, ApexPostDbContext db)
    {
        var request = context.Request;
        // The Week 4 scans endpoint has its own transaction/idempotency protocol.
        if (request.Path.Value?.EndsWith("/scans", StringComparison.OrdinalIgnoreCase) == true ||
            !(HttpMethods.IsPost(request.Method) || HttpMethods.IsPatch(request.Method))
            || !request.Headers.TryGetValue("Idempotency-Key", out var raw)
            || context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }
        if (!Guid.TryParse(raw.ToString(), out var key) ||
            !Guid.TryParse(request.Headers["X-Device-Id"].ToString(), out var device))
        {
            await Results.Problem(statusCode: 400, detail: "Valid idempotency and device IDs are required.").ExecuteAsync(context);
            return;
        }
        var actor = context.User.FindFirstValue("sub") ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actor))
        {
            context.Response.StatusCode = 401;
            return;
        }

        request.EnableBuffering(bufferThreshold: 30 * 1024, bufferLimit: 512 * 1024);
        string hash;
        try
        {
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            sha.AppendData(Encoding.UTF8.GetBytes($"{request.Method}\n{request.Path}{request.QueryString}\n{request.Headers["If-Match"]}\n"));
            var buffer = new byte[8192];
            int read;
            while ((read = await request.Body.ReadAsync(buffer, context.RequestAborted)) != 0)
                sha.AppendData(buffer.AsSpan(0, read));
            hash = Convert.ToHexString(sha.GetHashAndReset());
        }
        catch (IOException)
        {
            await Results.Problem(statusCode: 413, detail: "Request too large.").ExecuteAsync(context);
            return;
        }
        finally { request.Body.Position = 0; }

        var original = context.Response.Body;
        using var output = new MemoryStream();
        context.Response.Body = output;
        var invoked = false;
        IdempotencyKey? receipt = null;
        try
        {
            var strategy = db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                db.ChangeTracker.Clear();
                await using var transaction = await db.Database.BeginTransactionAsync(context.RequestAborted);
                // HOLDLOCK takes a key range lock even before a receipt exists.
                receipt = await db.Set<IdempotencyKey>()
                    .FromSqlInterpolated($"SELECT * FROM dbo.IdempotencyKeys WITH (UPDLOCK,HOLDLOCK) WHERE Id = {key}")
                    .AsNoTracking().SingleOrDefaultAsync(context.RequestAborted);
                if (receipt is not null)
                {
                    await transaction.CommitAsync(context.RequestAborted);
                    return;
                }

                // Never invoke an MVC action twice inside one request after a transient failure.
                // The device retries using the original key if the transaction rolled back.
                if (invoked)
                    throw new InvalidOperationException("Retry the operation using the same idempotency key.");
                invoked = true;
                await next(context);
                if (context.Response.StatusCode is >= 200 and < 300)
                {
                    receipt = new IdempotencyKey
                    {
                        Id = key, DeviceId = device, Actor = actor, RequestHash = hash,
                        StatusCode = context.Response.StatusCode, ContentType = context.Response.ContentType,
                        Location = context.Response.Headers["Location"].ToString(), Response = output.ToArray()
                    };
                    db.Add(receipt);
                    await db.SaveChangesAsync(context.RequestAborted);
                    await transaction.CommitAsync(context.RequestAborted);
                }
                // Error responses do not commit business writes or reserve the key.
            });
        }
        finally { context.Response.Body = original; }

        if (receipt is not null)
        {
            if (receipt.Actor != actor || receipt.DeviceId != device || receipt.RequestHash != hash)
            {
                context.Response.Clear();
                await Results.Problem(statusCode: 409, detail: "Idempotency key was already used for another request.").ExecuteAsync(context);
                return;
            }
            context.Response.StatusCode = receipt.StatusCode;
            context.Response.ContentType = receipt.ContentType;
            if (!string.IsNullOrEmpty(receipt.Location)) context.Response.Headers["Location"] = receipt.Location;
            await original.WriteAsync(receipt.Response, context.RequestAborted);
        }
        else
        {
            output.Position = 0;
            await output.CopyToAsync(original, context.RequestAborted);
        }
    }
}
