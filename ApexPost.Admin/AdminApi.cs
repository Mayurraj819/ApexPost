using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ApexPost.Admin;

public sealed class AdminApi(HttpClient client)
{
    private const string Shipments = "api/v2/shipments";

    public Task<AdminSession> VerifyAsync(string token, CancellationToken ct) =>
        SendAsync<AdminSession>(HttpMethod.Get, "api/admin/session", token, ct);

    public Task<ShipmentPage> ListAsync(int page, string token, CancellationToken ct) =>
        SendAsync<ShipmentPage>(HttpMethod.Get, $"{Shipments}?page={page}&pageSize=20", token, ct);

    public Task<Shipment> GetAsync(string tracking, string token, CancellationToken ct) =>
        SendAsync<Shipment>(HttpMethod.Get, PathFor(tracking), token, ct);

    public Task<Scan[]> ScansAsync(string tracking, string token, CancellationToken ct) =>
        SendAsync<Scan[]>(HttpMethod.Get, $"{PathFor(tracking)}/scans", token, ct);

    public Task<Shipment> SaveAsync(string? tracking, ShipmentInput input, string token, CancellationToken ct) =>
        SendAsync<Shipment>(tracking is null ? HttpMethod.Post : HttpMethod.Put,
            tracking is null ? Shipments : PathFor(tracking), token, ct, input);

    public async Task DeleteAsync(string tracking, string token, CancellationToken ct) =>
        _ = await SendAsync<object?>(HttpMethod.Delete, PathFor(tracking), token, ct);

    private static string PathFor(string tracking) => $"{Shipments}/{Uri.EscapeDataString(tracking)}";

    private async Task<T> SendAsync<T>(HttpMethod method, string path, string token, CancellationToken ct, ShipmentInput? input = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (input is not null)
                request.Content = JsonContent.Create(input);

            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                throw new AdminApiException(response.StatusCode, await ReadErrorAsync(response, ct));

            if (response.StatusCode == HttpStatusCode.NoContent)
                return default!;

            return await response.Content.ReadFromJsonAsync<T>(ct)
                ?? throw new AdminApiException(response.StatusCode, "The API returned an empty response.");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or FormatException ||
            ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            throw new AdminApiException(null, "The ApexPost API could not be reached or returned an invalid response.");
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        switch (response.StatusCode)
        {
            case HttpStatusCode.Unauthorized: return "Your token is invalid or expired. Sign in again.";
            case HttpStatusCode.Forbidden: return "Your account does not have permission for this operation.";
            case HttpStatusCode.NotFound: return "The requested shipment was not found.";
        }

        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            try
            {
                var problem = await response.Content.ReadFromJsonAsync<ApiProblem>(ct);
                if (problem?.Errors is { Count: > 0 } errors)
                    return string.Join(" ", errors.SelectMany(field => field.Value.Select(message => $"{field.Key}: {message}")));
                if (!string.IsNullOrWhiteSpace(problem?.Detail))
                    return problem.Detail;
            }
            catch (JsonException)
            {
                // Fall back to the HTTP status when a proxy returns a non-JSON response.
            }

            return response.StatusCode == HttpStatusCode.Conflict
                ? "This operation conflicts with the current shipment state."
                : "Check the shipment values and submit again.";
        }

        return $"The API returned HTTP {(int)response.StatusCode}.";
    }

    private sealed record ApiProblem(string? Detail, Dictionary<string, string[]>? Errors);
}

public sealed class AdminApiException(HttpStatusCode? status, string message) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}
