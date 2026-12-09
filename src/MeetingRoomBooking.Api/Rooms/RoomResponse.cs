using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Api.Rooms;

public sealed record RoomResponse
{
    public RoomResponse(int id, string name, int capacity, decimal? pricePerHourEur, bool isPaid)
    {
        Id = id;
        Name = name;
        Capacity = capacity;
        PricePerHourEur = pricePerHourEur;
        IsPaid = isPaid;
    }

    public int Id { get; }

    public string Name { get; }

    public int Capacity { get; }

    /// <summary>Price of one hour in EUR; <c>null</c> for a free room.</summary>
    public decimal? PricePerHourEur { get; }

    /// <summary>Whether a booking of the room must be paid before it is confirmed.</summary>
    public bool IsPaid { get; }

    public static RoomResponse FromEntity(Room room) =>
        new(room.Id, room.Name, room.Capacity, room.PricePerHourEur, room.IsPaid);
}
