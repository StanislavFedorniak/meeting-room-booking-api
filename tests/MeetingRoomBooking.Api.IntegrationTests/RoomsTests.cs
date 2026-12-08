using System.Net;
using System.Net.Http.Json;
using MeetingRoomBooking.Api.Rooms;

namespace MeetingRoomBooking.Api.IntegrationTests;

public sealed class RoomsTests
{
    private readonly PostgresApiFactory _factory;

    public RoomsTests(PostgresApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetRooms_ReturnsSeededRoomsOrderedByName()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/rooms", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rooms = await response.Content.ReadFromJsonAsync<List<RoomResponse>>(TestContext.Current.CancellationToken);
        Assert.NotNull(rooms);
        Assert.Equal(["Andromeda", "Orion", "Vega"], rooms.Select(room => room.Name));
    }
}
