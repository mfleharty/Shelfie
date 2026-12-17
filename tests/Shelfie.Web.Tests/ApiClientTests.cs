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

    // The Session is never initialized here, so its storage is not touched and no login header is sent.
    private static ApiClient Client(HttpMessageHandler handler)
        => new(new HttpClient(handler) { BaseAddress = new Uri("http://shelfie.test") }, new Session(null!));

    private sealed class RecordingHandler(HttpStatusCode status, string json) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }
}
