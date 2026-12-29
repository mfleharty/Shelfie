using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shelfie.Contracts.Models;
using Shelfie.Contracts.Requests;

namespace Shelfie.Web.Services;

/// <summary>A failure reported by the API, carrying a message that is safe to show to the user.</summary>
public sealed class ApiException(string message, HttpStatusCode status) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}

/// <summary>Typed client for Shelfie.API. Sends the fake-login header for the current Session.</summary>
public sealed class ApiClient(HttpClient http, Session session)
{
    private const string LoginHeader = "X-Shelfie-User";

    // Users
    public Task<List<User>> ListUsersAsync() => GetAsync<List<User>>("/api/users");
    public Task<User> ChangeResidenceAsync(string address) => SendAsync<User>(HttpMethod.Put, "/api/users/me/residence", new ChangeResidenceRequest(address));

    // Tools
    public Task<List<ToolListing>> ListVisibleToolsAsync() => GetAsync<List<ToolListing>>("/api/tools");
    public Task<List<Tool>> ListMyToolsAsync() => GetAsync<List<Tool>>("/api/tools/mine");
    public Task<Tool> AddToolAsync(AddToolRequest r) => SendAsync<Tool>(HttpMethod.Post, "/api/tools", r);
    public Task DeleteToolAsync(Guid toolId) => SendAsync<object>(HttpMethod.Delete, $"/api/tools/{toolId}", null);

    // Photos
    public Task<List<ToolPhoto>> ListPhotosAsync(Guid toolId, CancellationToken ct = default)
        => SendAsync<List<ToolPhoto>>(HttpMethod.Get, $"/api/tools/{toolId}/photos", null, ct);
    public Task<ToolPhoto> MakeThumbnailAsync(Guid photoId, CancellationToken ct = default)
        => SendAsync<ToolPhoto>(HttpMethod.Put, $"/api/photos/{photoId}/thumbnail", null, ct);
    public Task DeletePhotoAsync(Guid photoId, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Delete, $"/api/photos/{photoId}", null, ct);

    public Task<ToolPhoto> UploadPhotoAsync(Guid toolId, string fileName, Stream content, CancellationToken ct = default)
    {
        var form = new MultipartFormDataContent { { new StreamContent(content), "file", fileName } };
        return SendAsync<ToolPhoto>(HttpMethod.Post, $"/api/tools/{toolId}/photos", form, ct);
    }

    /// <summary>A Photo's file content, or null when there is no such Photo.</summary>
    public async Task<PhotoContent?> GetPhotoContentAsync(Guid photoId, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"/api/photos/{photoId}/content", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        if (!response.IsSuccessStatusCode) throw await ToExceptionAsync(response, ct);
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        return new PhotoContent(contentType, await response.Content.ReadAsByteArrayAsync(ct));
    }

    // Availability Windows
    public Task<List<AvailabilityWindow>> ListWindowsAsync(Guid toolId) => GetAsync<List<AvailabilityWindow>>($"/api/tools/{toolId}/windows");
    public Task<AvailabilityWindow> PublishWindowAsync(Guid toolId, DateOnly start, DateOnly end)
        => SendAsync<AvailabilityWindow>(HttpMethod.Post, $"/api/tools/{toolId}/windows", new PublishWindowRequest(start, end));
    public Task RemoveWindowAsync(Guid windowId) => SendAsync<object>(HttpMethod.Delete, $"/api/windows/{windowId}", null);

    // Reservations
    public Task<List<Reservation>> ListToolReservationsAsync(Guid toolId) => GetAsync<List<Reservation>>($"/api/tools/{toolId}/reservations");
    public Task<Reservation> RequestReservationAsync(Guid toolId, DateOnly start, DateOnly end)
        => SendAsync<Reservation>(HttpMethod.Post, $"/api/tools/{toolId}/reservations", new RequestReservationRequest(start, end));
    public Task<List<Reservation>> ListMyReservationsAsync() => GetAsync<List<Reservation>>("/api/reservations/mine");
    public Task<List<IncomingReservation>> ListIncomingReservationsAsync() => GetAsync<List<IncomingReservation>>("/api/reservations/incoming");
    public Task<Reservation> AcceptAsync(Guid id) => SendAsync<Reservation>(HttpMethod.Post, $"/api/reservations/{id}/accept", null);
    public Task<Reservation> DeclineAsync(Guid id) => SendAsync<Reservation>(HttpMethod.Post, $"/api/reservations/{id}/decline", null);
    public Task<Reservation> CancelReservationAsync(Guid id, CancellationToken ct = default)
        => SendAsync<Reservation>(HttpMethod.Post, $"/api/reservations/{id}/cancel", null, ct);

    // Demo clock (null when the API does not expose it)
    public async Task<DemoClockStatus?> GetClockAsync()
    {
        try { return await GetAsync<DemoClockStatus>("/api/demo/clock"); }
        catch (ApiException e) when (e.Status == HttpStatusCode.NotFound) { return null; }
        catch (HttpRequestException) { return null; }
    }
    public Task<DemoClockStatus> AdvanceClockAsync(int days) => SendAsync<DemoClockStatus>(HttpMethod.Post, "/api/demo/clock", new SetDemoClockRequest(null, days));
    public Task<DemoClockStatus> ResetClockAsync() => SendAsync<DemoClockStatus>(HttpMethod.Delete, "/api/demo/clock", null);

    private Task<T> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);

    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(method, url);
        if (session.UserId is { } id) request.Headers.Add(LoginHeader, id.ToString());
        request.Content = body switch
        {
            null => null,
            HttpContent content => content,
            _ => JsonContent.Create(body, body.GetType()),
        };

        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw await ToExceptionAsync(response, ct);
        if (response.StatusCode == HttpStatusCode.NoContent || typeof(T) == typeof(object)) return default!;
        return (await response.Content.ReadFromJsonAsync<T>(ct))!;
    }

    private static async Task<ApiException> ToExceptionAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var message = $"The server returned {(int)response.StatusCode}.";
        try
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } d)
                message = d;
        }
        catch
        {
            // Not a problem-details body: keep the generic message.
        }
        return new ApiException(message, response.StatusCode);
    }
}
