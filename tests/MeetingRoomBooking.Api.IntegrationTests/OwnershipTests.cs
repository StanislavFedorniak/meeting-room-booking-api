using System.Net;
using System.Net.Http.Json;
using MeetingRoomBooking.Api.Bookings;
using MeetingRoomBooking.Api.Users;

namespace MeetingRoomBooking.Api.IntegrationTests;

public sealed class OwnershipTests : IAsyncLifetime
{
    private const int RoomId = 1;

    private readonly PostgresApiFactory _factory;

    public OwnershipTests(PostgresApiFactory factory)
    {
        _factory = factory;
    }

    public async ValueTask InitializeAsync()
    {
        await _factory.ResetAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task CancelBooking_ByAnotherUser_Returns403AndKeepsBooking()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var bob = await _factory.CreateAuthenticatedClientAsync(TestUsers.Bob);
        var booking = await CreateBookingAsync(alice, "Alice's meeting", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z");

        using var cancel = await bob.PostAsync($"/api/bookings/{booking.Id}/cancel", null, ct);

        Assert.Equal(HttpStatusCode.Forbidden, cancel.StatusCode);
        Assert.Equal("application/problem+json", cancel.Content.Headers.ContentType?.MediaType);
        var stored = await alice.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);
        Assert.NotNull(stored);
        Assert.Equal("Confirmed", stored.Status);
    }

    [Fact]
    public async Task GetBooking_ByAnotherUser_Returns404()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var bob = await _factory.CreateAuthenticatedClientAsync(TestUsers.Bob);
        var booking = await CreateBookingAsync(alice, "Alice's meeting", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z");

        using var response = await bob.GetAsync($"/api/bookings/{booking.Id}", ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Admin_CanViewAndCancelAnotherUsersBooking()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var admin = await _factory.CreateAuthenticatedClientAsync(TestUsers.Admin);
        var booking = await CreateBookingAsync(alice, "Alice's meeting", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z");

        var viewed = await admin.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);
        using var cancel = await admin.PostAsync($"/api/bookings/{booking.Id}/cancel", null, ct);

        Assert.NotNull(viewed);
        Assert.False(viewed.IsMine);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        var cancelled = await cancel.Content.ReadFromJsonAsync<BookingResponse>(ct);
        Assert.Equal("Cancelled", cancelled?.Status);
    }

    [Fact]
    public async Task RoomSchedule_ShowsEveryonesBookingsWithIsMineAndNoOwnerData()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var bob = await _factory.CreateAuthenticatedClientAsync(TestUsers.Bob);
        var aliceBooking = await CreateBookingAsync(alice, "Alice's meeting", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z");
        var bobBooking = await CreateBookingAsync(bob, "Bob's meeting", "2026-12-10T11:00:00Z", "2026-12-10T12:00:00Z");

        var scheduleUrl = $"/api/rooms/{RoomId}/bookings?date=2026-12-10";
        var bobsView = await bob.GetFromJsonAsync<List<BookingResponse>>(scheduleUrl, ct);
        var json = await bob.GetStringAsync(scheduleUrl, ct);

        Assert.NotNull(bobsView);
        Assert.Equal(
            [(aliceBooking.Id, false), (bobBooking.Id, true)],
            bobsView.Select(booking => (booking.Id, booking.IsMine)));
        Assert.DoesNotContain("@", json, StringComparison.Ordinal);
        Assert.DoesNotContain("owner", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateBooking_OwnerIdInBody_IsIgnored()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var bob = await _factory.CreateAuthenticatedClientAsync(TestUsers.Bob);
        var aliceUser = await alice.GetFromJsonAsync<UserResponse>("/api/users/me", ct);
        Assert.NotNull(aliceUser);

        using var response = await bob.PostAsJsonAsync(
            "/api/bookings",
            new
            {
                roomId = RoomId,
                title = "Spoofed",
                start = "2026-12-10T10:00:00Z",
                end = "2026-12-10T11:00:00Z",
                ownerId = aliceUser.Id,
            },
            ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<BookingResponse>(ct);
        Assert.True(created?.IsMine);
        Assert.Empty((await alice.GetFromJsonAsync<List<BookingResponse>>("/api/bookings/mine", ct)) ?? []);
    }

    [Fact]
    public async Task GetMine_ReturnsOnlyOwnBookingsUpcomingFirstThenPastLatestFirst()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var bob = await _factory.CreateAuthenticatedClientAsync(TestUsers.Bob);
        var earliestPast = await CreateBookingAsync(alice, "Past 1", "2026-12-02T10:00:00Z", "2026-12-02T11:00:00Z");
        var laterUpcoming = await CreateBookingAsync(alice, "Upcoming 2", "2026-12-20T10:00:00Z", "2026-12-20T11:00:00Z");
        var latestPast = await CreateBookingAsync(alice, "Past 2", "2026-12-03T10:00:00Z", "2026-12-03T11:00:00Z");
        var soonUpcoming = await CreateBookingAsync(alice, "Upcoming 1", "2026-12-10T10:00:00Z", "2026-12-10T11:00:00Z");
        await CreateBookingAsync(bob, "Bob's meeting", "2026-12-11T10:00:00Z", "2026-12-11T11:00:00Z");

        _factory.Time.UtcNow = new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
        using var aliceLater = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        var mine = await aliceLater.GetFromJsonAsync<List<BookingResponse>>("/api/bookings/mine", ct);

        Assert.NotNull(mine);
        Assert.Equal(
            [soonUpcoming.Id, laterUpcoming.Id, latestPast.Id, earliestPast.Id],
            mine.Select(booking => booking.Id));
        Assert.All(mine, booking => Assert.True(booking.IsMine));
    }

    private static async Task<BookingResponse> CreateBookingAsync(HttpClient client, string title, string start, string end)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/bookings",
            new { roomId = RoomId, title, start, end },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(booking);
        return booking;
    }
}
