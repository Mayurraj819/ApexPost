using System.Net.Http.Json;

namespace ApexPost.Client;

public sealed class BranchSession
{
    public required string Username { get; init; }
    public required string Role { get; init; }
    public required string AccessToken { get; init; }
    public required DateTimeOffset ExpiresAtUtc { get; init; }
}

public partial class ApexPostClient
{
    // Authentication is maintained separately from the generated shipment contract.
    public async Task<BranchSession> LoginAsync(string username, string password,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync("api/v2/auth/login",
            new { username, password }, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new ApiException("Sign-in failed", (int)response.StatusCode,
                await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false),
                new Dictionary<string, IEnumerable<string>>(), null);

        var session = await response.Content.ReadFromJsonAsync<BranchSession>(
            cancellationToken: cancellationToken).ConfigureAwait(false);
        if (session is null || string.IsNullOrWhiteSpace(session.AccessToken) ||
            string.IsNullOrWhiteSpace(session.Role) || string.IsNullOrWhiteSpace(session.Username))
            throw new System.Text.Json.JsonException("Incomplete login response.");
        return session;
    }
}
