namespace MeetingRoomBooking.Core.Entities;

public class Room
{
    public Room(string name, int capacity, decimal? pricePerHourEur)
    {
        Name = name;
        Capacity = capacity;
        PricePerHourEur = pricePerHourEur;
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    public int Capacity { get; private set; }

    /// <summary>Price of one hour in EUR; <c>null</c> for a free room.</summary>
    public decimal? PricePerHourEur { get; private set; }

    public bool IsPaid => PricePerHourEur is not null;
}
