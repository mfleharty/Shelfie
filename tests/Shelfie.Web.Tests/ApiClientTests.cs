using System.Net;
using System.Text;
using System.Text.Json;
using Shelfie.Contracts.Models;
using Shelfie.Web.Services;

namespace Shelfie.Web.Tests;

public sealed class ApiClientTests
{
    [Fact]
    public async Task Cancelling_a_Reservation_posts_to_its_cancel_endpoint_and_returns_the_Cancelled_Reservation()
    {
        var id = Guid.NewGuid();
        var cancelled = new Reservation(id, Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 6, 10), new DateOnly(2026, 6, 12), ReservationStatus.Cancelled);
        var handler = new RecordingHandler(HttpStatusCode.OK, JsonSerializer.Serialize(cancelled, JsonSerializerOptions.Web));

        var result = await Client(handler).CancelReservationAsync(id);

        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal($"/api/reservations/{id}/cancel", handler.Request.RequestUri!.AbsolutePath);
        Assert.Equal(ReservationStatus.Cancelled, result.Status);
    }

    [Fact]
    public async Task A_refused_cancel_surfaces_the_APIs_message()
    {
        const string message = "An Accepted Reservation can only be Cancelled up to the day before its first day.";
        var handler = new RecordingHandler(HttpStatusCode.UnprocessableEntity, JsonSerializer.Serialize(new { detail = message }));

        var e = await Assert.ThrowsAsync<ApiException>(() => Client(handler).CancelReservationAsync(Guid.NewGuid()));

        Assert.Equal(message, e.Message);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, e.Status);
    }

    [Fact]
    public async Task Uploading_a_Photo_posts_the_file_as_a_form_to_the_Tools_photos()
    {
        var toolId = Guid.NewGuid();
        var uploaded = new ToolPhoto(Guid.NewGuid(), toolId, "image/png", true, DateTimeOffset.UnixEpoch);
        var handler = new RecordingHandler(HttpStatusCode.Created, JsonSerializer.Serialize(uploaded, JsonSerializerOptions.Web));

        var result = await Client(handler).UploadPhotoAsync(toolId, "drill.png", new MemoryStream([1, 2, 3]));

        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal($"/api/tools/{toolId}/photos", handler.Request.RequestUri!.AbsolutePath);
        Assert.Equal("multipart/form-data", handler.ContentType);
        Assert.Contains("filename=drill.png", handler.Body);
        Assert.Equal(uploaded, result);
    }

    [Fact]
    public async Task A_Photos_content_comes_back_with_its_media_type_and_a_missing_Photo_is_null()
    {
        var photoId = Guid.NewGuid();
        var handler = new RecordingHandler(HttpStatusCode.OK, "PNGDATA", "image/png");

        var content = await Client(handler).GetPhotoContentAsync(photoId);

        Assert.Equal($"/api/photos/{photoId}/content", handler.Request!.RequestUri!.AbsolutePath);
        Assert.Equal("image/png", content!.ContentType);
        Assert.Equal("PNGDATA"u8.ToArray(), content.Bytes);
        Assert.Null(await Client(new RecordingHandler(HttpStatusCode.NotFound, "")).GetPhotoContentAsync(photoId));
    }

    // The Session is never initialized here, so its storage is not touched and no login header is sent.
    private static ApiClient Client(HttpMessageHandler handler)
        => new(new HttpClient(handler) { BaseAddress = new Uri("http://shelfie.test") }, new Session(null!));

    private sealed class RecordingHandler(HttpStatusCode status, string body, string mediaType = "application/json") : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? ContentType { get; private set; }
        public string Body { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Request = request;
            ContentType = request.Content?.Headers.ContentType?.MediaType;
            Body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) };
        }
    }
}
