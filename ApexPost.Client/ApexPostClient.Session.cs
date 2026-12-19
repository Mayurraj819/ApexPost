using System.Net.Http.Json;

namespace ApexPost.Client;

public partial class ApexPostClient
{
    private sealed record TokenReply(string AccessToken);

    // Development-only endpoint excluded from OpenAPI. Keep generated source intact.
    public async Task<string> SignInDevelopmentAsync(string courierId, string key, string role)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "dev/token")
        {
            Content = JsonContent.Create(new { courierId, role })
        };
        request.Headers.Add("X-Development-Key", key);
        using var response = await _httpClient.SendAsync(request).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new ApiException("Sign-in failed", (int)response.StatusCode,
                await response.Content.ReadAsStringAsync(), new Dictionary<string,IEnumerable<string>>(), null);

        var result = await response.Content.ReadFromJsonAsync<TokenReply>();
        return result?.AccessToken ?? throw new InvalidDataException("Missing token");
    }
}
