using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Api.Rooms;

public sealed record RoomResponse
{
    public RoomResponse(int id, string name, int capacity)
    {
        Id = id;
        Name = name;
        Capacity = capacity;
    }

    public int Id { get; }

    public string Name { get; }

    public int Capacity { get; }

    public static RoomResponse FromEntity(Room room) => new(room.Id, room.Name, room.Capacity);
}
