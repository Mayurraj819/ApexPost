using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ApexPost.Branch;

public sealed class TokenStorageService
{
    private const string SessionKey = "week10.session";
    private const string DeviceKey = "week10.device";
    private const string PayloadKey = "week10.payload-key";
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task StoreAsync(BranchSession session)
    {
        try { await SecureStorage.Default.SetAsync(SessionKey, JsonSerializer.Serialize(session)); }
        catch { Clear(); throw new DeviceOperationException("Secure storage is unavailable. Sign in again."); }
    }

    public async Task<BranchSession?> ReadAsync(bool allowExpired = false)
    {
        try
        {
            var json = await SecureStorage.Default.GetAsync(SessionKey);
            if (json is null) return null;
            var session = JsonSerializer.Deserialize<BranchSession>(json);
            if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
            {
                Clear();
                return null;
            }
            if (!allowExpired && session.ExpiresAtUtc <= DateTimeOffset.UtcNow) return null;
            return session;
        }
        catch { Clear(); return null; }
    }

    public void Clear()
    {
        try { SecureStorage.Default.Remove(SessionKey); } catch { /* sign-in is still required */ }
        // Week 9 kept only an in-memory access token. Remove any former experimental keys.
        foreach (var key in new[] { "access_token", "refresh_token", "accessToken", "refreshToken", "jwt" })
            Preferences.Default.Remove(key);
    }

    public async Task<Guid> DeviceIdAsync()
    {
        await gate.WaitAsync();
        try
        {
            if (Guid.TryParse(await SecureStorage.Default.GetAsync(DeviceKey), out var id)) return id;
            id = Guid.NewGuid();
            await SecureStorage.Default.SetAsync(DeviceKey, id.ToString("D"));
            return id;
        }
        catch { Clear(); throw new DeviceOperationException("Secure device storage is unavailable. Sign in again."); }
        finally { gate.Release(); }
    }

    private async Task<byte[]> PayloadKeyAsync(bool create)
    {
        await gate.WaitAsync();
        try
        {
            var stored = await SecureStorage.Default.GetAsync(PayloadKey);
            if (stored is not null) return Convert.FromBase64String(stored);
            if (!create) throw new CryptographicException("Outbox key is missing.");
            var key = RandomNumberGenerator.GetBytes(32);
            await SecureStorage.Default.SetAsync(PayloadKey, Convert.ToBase64String(key));
            return key;
        }
        catch { Clear(); throw new DeviceOperationException("Secure outbox storage is unavailable. Sign in again."); }
        finally { gate.Release(); }
    }

    // Pending creates need real contact details to send; store their payload encrypted,
    // not as cleartext in the Couchbase Community Edition file.
    public async Task<string> ProtectAsync(string json)
    {
        var key = await PayloadKeyAsync(true);
        var plain = Encoding.UTF8.GetBytes(json);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var tag = new byte[16];
        var cipher = new byte[plain.Length];
        try
        {
            using var aes = new AesGcm(key, 16);
            aes.Encrypt(nonce, plain, cipher, tag);
            return Convert.ToBase64String([.. nonce, .. tag, .. cipher]);
        }
        finally { CryptographicOperations.ZeroMemory(key); CryptographicOperations.ZeroMemory(plain); }
    }

    public async Task<string> UnprotectAsync(string payload)
    {
        var key = await PayloadKeyAsync(false);
        var bytes = Convert.FromBase64String(payload);
        var plain = new byte[bytes.Length - 28];
        try
        {
            using var aes = new AesGcm(key, 16);
            aes.Decrypt(bytes.AsSpan(0, 12), bytes.AsSpan(28), bytes.AsSpan(12, 16), plain);
            return Encoding.UTF8.GetString(plain);
        }
        finally { CryptographicOperations.ZeroMemory(key); CryptographicOperations.ZeroMemory(plain); }
    }
}

public sealed class AuthTokenHandler(TokenStorageService tokens) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri?.AbsolutePath.EndsWith("/auth/login", StringComparison.Ordinal) != true)
        {
            var session = await tokens.ReadAsync();
            if (session is null)
                return new HttpResponseMessage(HttpStatusCode.Unauthorized) { RequestMessage = request, Content = new StringContent("") };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        }
        return await base.SendAsync(request, cancellationToken);
    }
}
