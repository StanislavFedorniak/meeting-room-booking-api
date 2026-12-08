using MeetingRoomBooking.Core.Enums;

namespace MeetingRoomBooking.Core.Entities;

public class Booking
{
    public const int TitleMaxLength = 200;

    public Booking(int roomId, string title, DateTime startUtc, DateTime endUtc, DateTime createdAtUtc)
    {
        RoomId = roomId;
        Title = title;
        StartUtc = startUtc;
        EndUtc = endUtc;
        CreatedAtUtc = createdAtUtc;
        Status = BookingStatus.Active;
    }

    public int Id { get; private set; }

    public int RoomId { get; private set; }

    public string Title { get; private set; }

    public DateTime StartUtc { get; private set; }

    public DateTime EndUtc { get; private set; }

    public BookingStatus Status { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? CancelledAtUtc { get; private set; }
}
