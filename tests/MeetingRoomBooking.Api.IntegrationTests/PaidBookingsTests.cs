using System.Net;
using System.Net.Http.Json;
using MeetingRoomBooking.Api.Bookings;
using MeetingRoomBooking.Api.Rooms;

namespace MeetingRoomBooking.Api.IntegrationTests;

public sealed class PaidBookingsTests : IAsyncLifetime
{
    private const int FreeRoomId = 1;
    private const int PaidRoomId = 4;
    private const string Start = "2026-12-10T10:00:00Z";
    private const string End = "2026-12-10T11:00:00Z";

    private static readonly TimeSpan PendingTimeout = TimeSpan.FromMinutes(15);

    private readonly PostgresApiFactory _factory;

    public PaidBookingsTests(PostgresApiFactory factory)
    {
        _factory = factory;
    }

    public async ValueTask InitializeAsync()
    {
        await _factory.ResetAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetRooms_ShowsPriceOfPaidRoomsOnly()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        var rooms = await client.GetFromJsonAsync<List<RoomResponse>>("/api/rooms", TestContext.Current.CancellationToken);

        Assert.NotNull(rooms);
        var paid = Assert.Single(rooms, room => room.IsPaid);
        Assert.Equal(PaidRoomId, paid.Id);
        Assert.Equal(25.00m, paid.PricePerHourEur);
        Assert.All(rooms.Where(room => !room.IsPaid), room => Assert.Null(room.PricePerHourEur));
    }

    [Fact]
    public async Task CreateBooking_FreeRoom_IsConfirmedWithoutPaymentDeadline()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        var booking = await CreateBookingAsync(client, FreeRoomId);

        Assert.Equal("Confirmed", booking.Status);
        Assert.Null(booking.PaymentDueAtUtc);
        Assert.Null(booking.Charge);
    }

    [Fact]
    public async Task CreateBooking_PaidRoom_IsPendingPaymentAndHoldsTheSlot()
    {
        using var alice = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var bob = await _factory.CreateAuthenticatedClientAsync(TestUsers.Bob);
        var ct = TestContext.Current.CancellationToken;

        var booking = await CreateBookingAsync(alice, PaidRoomId);

        Assert.Equal("PendingPayment", booking.Status);
        Assert.Equal((PostgresApiFactory.DefaultUtcNow + PendingTimeout).UtcDateTime, booking.PaymentDueAtUtc);

        var schedule = await bob.GetFromJsonAsync<List<BookingResponse>>(
            $"/api/rooms/{PaidRoomId}/bookings?date=2026-12-10", ct);
        var scheduled = Assert.Single(schedule!);
        Assert.Equal(booking.Id, scheduled.Id);
        Assert.Equal("PendingPayment", scheduled.Status);

        using var overlapping = await PostBookingAsync(bob, PaidRoomId);
        Assert.Equal(HttpStatusCode.Conflict, overlapping.StatusCode);
    }

    [Fact]
    public async Task CreateBooking_AfterPaymentDeadline_ExpiresStalePendingBookingAndTakesTheSlot()
    {
        using var alice = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var bob = await _factory.CreateAuthenticatedClientAsync(TestUsers.Bob);
        var ct = TestContext.Current.CancellationToken;
        var stale = await CreateBookingAsync(alice, PaidRoomId);

        _factory.Time.UtcNow = PostgresApiFactory.DefaultUtcNow + PendingTimeout;

        var replacement = await CreateBookingAsync(bob, PaidRoomId);
        Assert.Equal("PendingPayment", replacement.Status);

        var expired = await alice.GetFromJsonAsync<BookingResponse>($"/api/bookings/{stale.Id}", ct);
        Assert.Equal("Expired", expired?.Status);
        Assert.Null(expired?.PaymentDueAtUtc);
    }

    [Fact]
    public async Task ExpirySweep_ExpiresOnlyBookingsWhosePaymentIsOverdue()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        var ct = TestContext.Current.CancellationToken;
        var overdue = await CreateBookingAsync(client, PaidRoomId);

        _factory.Time.UtcNow = PostgresApiFactory.DefaultUtcNow + TimeSpan.FromMinutes(10);
        var notYetDue = await CreateBookingAsync(client, PaidRoomId, "2026-12-11T10:00:00Z", "2026-12-11T11:00:00Z");

        _factory.Time.UtcNow = PostgresApiFactory.DefaultUtcNow + PendingTimeout;
        Assert.Equal(1, await _factory.RunExpirySweepAsync(ct));

        var first = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{overdue.Id}", ct);
        var second = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{notYetDue.Id}", ct);
        Assert.Equal("Expired", first?.Status);
        Assert.Equal("PendingPayment", second?.Status);
        Assert.Empty((await client.GetFromJsonAsync<List<BookingResponse>>(
            $"/api/rooms/{PaidRoomId}/bookings?date=2026-12-10", ct))!);
    }

    [Fact]
    public async Task CancelBooking_PendingPayment_FreesSlot_ExpiredBooking_Returns409()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        var ct = TestContext.Current.CancellationToken;
        var pending = await CreateBookingAsync(client, PaidRoomId);

        using var cancel = await client.PostAsync($"/api/bookings/{pending.Id}/cancel", null, ct);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal("Cancelled", (await cancel.Content.ReadFromJsonAsync<BookingResponse>(ct))?.Status);

        var rebooked = await CreateBookingAsync(client, PaidRoomId);
        _factory.Time.UtcNow = PostgresApiFactory.DefaultUtcNow + PendingTimeout;
        await _factory.RunExpirySweepAsync(ct);

        using var cancelExpired = await client.PostAsync($"/api/bookings/{rebooked.Id}/cancel", null, ct);
        Assert.Equal(HttpStatusCode.Conflict, cancelExpired.StatusCode);
        Assert.Equal("application/problem+json", cancelExpired.Content.Headers.ContentType?.MediaType);
    }

    private static Task<HttpResponseMessage> PostBookingAsync(
        HttpClient client, int roomId, string start = Start, string end = End) =>
        roomId == PaidRoomId
            ? client.PostAsJsonAsync(
                "/api/bookings",
                new { roomId, title = "Workshop", start, end, amount = 25m, currency = "EUR" },
                TestContext.Current.CancellationToken)
            : client.PostAsJsonAsync(
                "/api/bookings",
                new { roomId, title = "Workshop", start, end },
                TestContext.Current.CancellationToken);

    private static async Task<BookingResponse> CreateBookingAsync(
        HttpClient client, int roomId, string start = Start, string end = End)
    {
        using var response = await PostBookingAsync(client, roomId, start, end);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(booking);
        return booking;
    }
}
