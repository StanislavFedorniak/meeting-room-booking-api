using System.Net;
using System.Net.Http.Json;
using MeetingRoomBooking.Api.Bookings;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomBooking.Api.IntegrationTests;

public sealed class BookingsTests : IAsyncLifetime
{
    private const int RoomId = 1;
    private const string ProblemJson = "application/problem+json";

    private readonly PostgresApiFactory _factory;

    public BookingsTests(PostgresApiFactory factory)
    {
        _factory = factory;
    }

    public async ValueTask InitializeAsync()
    {
        await _factory.ResetAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task CreateBooking_OverlappingConfirmedBooking_Returns409_BackToBackBooking_Returns201()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        using var first = await PostBookingAsync(client, "Planning", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z");
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var created = await first.Content.ReadFromJsonAsync<BookingResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);
        Assert.Equal($"/api/bookings/{created.Id}", first.Headers.Location?.AbsolutePath);

        // Same instant range expressed with a +02:00 offset still overlaps 10:30-11:30Z.
        using var overlapping = await PostBookingAsync(
            client, "Overlap", "2026-12-10T12:30:00+02:00", "2026-12-10T13:30:00+02:00");
        Assert.Equal(HttpStatusCode.Conflict, overlapping.StatusCode);
        Assert.Equal(ProblemJson, overlapping.Content.Headers.ContentType?.MediaType);

        using var backToBack = await PostBookingAsync(client, "Retro", "2026-12-10T11:00:00Z", "2026-12-10T12:00:00Z");
        Assert.Equal(HttpStatusCode.Created, backToBack.StatusCode);
    }

    [Theory]
    [InlineData("Equal times", "2026-12-10T10:00:00Z", "2026-12-10T10:00:00Z", "end")]
    [InlineData("End before start", "2026-12-10T11:00:00Z", "2026-12-10T10:00:00Z", "end")]
    [InlineData("", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z", "title")]
    [InlineData("   ", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z", "title")]
    [InlineData("No offset", "2026-12-10T10:00:00", "2026-12-10T11:00:00Z", "$.start")]
    public async Task CreateBooking_InvalidInput_Returns400ValidationProblemDetails(
        string title, string start, string end, string expectedErrorKey)
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        using var response = await PostBookingAsync(client, title, start, end);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Contains(expectedErrorKey, problem.Errors.Keys);
    }

    [Theory]
    [InlineData("2026-11-30T23:00:00Z", "2026-12-01T00:30:00Z", "start")]
    [InlineData("2026-12-10T10:00:00Z", "2026-12-10T10:10:00Z", "end")]
    [InlineData("2026-12-10T08:00:00Z", "2026-12-10T17:00:00Z", "end")]
    [InlineData("2027-03-02T10:00:00Z", "2027-03-02T11:00:00Z", "start")]
    public async Task CreateBooking_OutsideTimeLimits_Returns400ValidationProblemDetails(
        string start, string end, string expectedErrorKey)
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        using var response = await PostBookingAsync(client, "Planning", start, end);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Contains(expectedErrorKey, problem.Errors.Keys);
    }

    [Fact]
    public async Task CancelBooking_AfterStart_Returns409AndKeepsBooking()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        var ct = TestContext.Current.CancellationToken;
        using var create = await PostBookingAsync(client, "Planning", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z");
        var booking = await create.Content.ReadFromJsonAsync<BookingResponse>(ct);
        Assert.NotNull(booking);

        _factory.Time.UtcNow = new DateTimeOffset(2026, 12, 10, 10, 30, 0, TimeSpan.Zero);
        using var laterClient = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        using var cancel = await laterClient.PostAsync($"/api/bookings/{booking.Id}/cancel", null, ct);
        Assert.Equal(HttpStatusCode.Conflict, cancel.StatusCode);
        Assert.Equal(ProblemJson, cancel.Content.Headers.ContentType?.MediaType);

        var stored = await laterClient.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);
        Assert.NotNull(stored);
        Assert.Equal("Confirmed", stored.Status);
    }

    private static Task<HttpResponseMessage> PostBookingAsync(HttpClient client, string title, string start, string end) =>
        client.PostAsJsonAsync(
            "/api/bookings",
            new { roomId = RoomId, title, start, end },
            TestContext.Current.CancellationToken);
}
