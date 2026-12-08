namespace MeetingRoomBooking.Services.Bookings;

public sealed record CreateBookingInput
{
    public CreateBookingInput(int roomId, string title, DateTime startUtc, DateTime endUtc)
    {
        RoomId = roomId;
        Title = title;
        StartUtc = startUtc;
        EndUtc = endUtc;
    }

    public int RoomId { get; }

    public string Title { get; }

    public DateTime StartUtc { get; }

    public DateTime EndUtc { get; }
}
