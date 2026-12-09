using System.Net;
using System.Net.Http.Json;
using MeetingRoomBooking.Api.Bookings;

namespace MeetingRoomBooking.Api.IntegrationTests;

public sealed class ScheduleAndCancelTests : IAsyncLifetime
{
    private const int RoomId = 1;
    private const int OtherRoomId = 2;

    private readonly PostgresApiFactory _factory;

    public ScheduleAndCancelTests(PostgresApiFactory factory)
    {
        _factory = factory;
    }

    public async ValueTask InitializeAsync()
    {
        await _factory.ResetAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetRoomSchedule_BookingSpanningMidnight_AppearsOnBothDaysOrderedByStart()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        var overnight = await CreateBookingAsync(client, RoomId, "Overnight", "2026-12-10T23:00:00Z", "2026-12-11T01:00:00Z");
        var morningDay2 = await CreateBookingAsync(client, RoomId, "Morning", "2026-12-11T09:00:00Z", "2026-12-11T10:00:00Z");
        var morningDay1 = await CreateBookingAsync(client, RoomId, "Standup", "2026-12-10T09:00:00Z", "2026-12-10T10:00:00Z");
        var endsAtDay1Start = await CreateBookingAsync(client, RoomId, "Night", "2026-12-09T22:00:00Z", "2026-12-10T00:00:00Z");
        await CreateBookingAsync(client, OtherRoomId, "Other room", "2026-12-10T12:00:00Z", "2026-12-10T13:00:00Z");

        var day0 = await GetScheduleAsync(client, RoomId, "2026-12-09");
        var day1 = await GetScheduleAsync(client, RoomId, "2026-12-10");
        var day2 = await GetScheduleAsync(client, RoomId, "2026-12-11");

        Assert.Equal([endsAtDay1Start.Id], day0.Select(booking => booking.Id));
        Assert.Equal([morningDay1.Id, overnight.Id], day1.Select(booking => booking.Id));
        Assert.Equal([overnight.Id, morningDay2.Id], day2.Select(booking => booking.Id));
    }

    [Fact]
    public async Task CancelBooking_RemovesFromScheduleKeepsRecordAndFreesSlot()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        var ct = TestContext.Current.CancellationToken;
        var booking = await CreateBookingAsync(client, RoomId, "Planning", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z");

        using var cancel = await client.PostAsync($"/api/bookings/{booking.Id}/cancel", null, ct);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        var cancelled = await cancel.Content.ReadFromJsonAsync<BookingResponse>(ct);
        Assert.NotNull(cancelled);
        Assert.Equal("Cancelled", cancelled.Status);
        Assert.NotNull(cancelled.CancelledAtUtc);

        Assert.Empty(await GetScheduleAsync(client, RoomId, "2026-12-10"));

        var stored = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);
        Assert.NotNull(stored);
        Assert.Equal("Cancelled", stored.Status);

        using var cancelAgain = await client.PostAsync($"/api/bookings/{booking.Id}/cancel", null, ct);
        Assert.Equal(HttpStatusCode.Conflict, cancelAgain.StatusCode);
        Assert.Equal("application/problem+json", cancelAgain.Content.Headers.ContentType?.MediaType);

        var rebooked = await CreateBookingAsync(client, RoomId, "Planning again", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z");
        Assert.Equal([rebooked.Id], (await GetScheduleAsync(client, RoomId, "2026-12-10")).Select(b => b.Id));
    }

    [Fact]
    public async Task CancelBooking_ConcurrentRequests_ExactlyOneSucceeds()
    {
        const int requestCount = 10;
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        var ct = TestContext.Current.CancellationToken;
        var booking = await CreateBookingAsync(client, RoomId, "Contested", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z");

        var responses = await Task.WhenAll(Enumerable.Range(0, requestCount)
            .Select(_ => client.PostAsync($"/api/bookings/{booking.Id}/cancel", null, ct)));

        try
        {
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
            Assert.All(
                responses.Where(response => response.StatusCode != HttpStatusCode.OK),
                response =>
                {
                    Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
                    Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
                });

            var stored = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);
            Assert.NotNull(stored);
            Assert.Equal("Cancelled", stored.Status);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    private static async Task<BookingResponse> CreateBookingAsync(
        HttpClient client, int roomId, string title, string start, string end)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/bookings",
            new { roomId, title, start, end },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(booking);
        return booking;
    }

    private static async Task<List<BookingResponse>> GetScheduleAsync(HttpClient client, int roomId, string date)
    {
        var bookings = await client.GetFromJsonAsync<List<BookingResponse>>(
            $"/api/rooms/{roomId}/bookings?date={date}", TestContext.Current.CancellationToken);

        Assert.NotNull(bookings);
        return bookings;
    }
}
