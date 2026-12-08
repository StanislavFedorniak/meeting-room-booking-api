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
        await _factory.ResetBookingsAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetRoomSchedule_BookingSpanningMidnight_AppearsOnBothDaysOrderedByStart()
    {
        using var client = _factory.CreateClient();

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
