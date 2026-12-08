namespace MeetingRoomBooking.Core.Entities;

public class Room
{
    public Room(string name, int capacity)
    {
        Name = name;
        Capacity = capacity;
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    public int Capacity { get; private set; }
}
