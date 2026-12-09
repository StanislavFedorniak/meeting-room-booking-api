using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Core.Exceptions;

namespace MeetingRoomBooking.Core.Entities;

public class Booking
{
    public const int TitleMaxLength = 200;

    public Booking(int roomId, int ownerId, string title, DateTime startUtc, DateTime endUtc, DateTime createdAtUtc)
    {
        RoomId = roomId;
        OwnerId = ownerId;
        Title = title;
        StartUtc = startUtc;
        EndUtc = endUtc;
        CreatedAtUtc = createdAtUtc;
        Status = BookingStatus.Active;
    }

    public int Id { get; private set; }

    public int RoomId { get; private set; }

    public int OwnerId { get; private set; }

    public string Title { get; private set; }

    public DateTime StartUtc { get; private set; }

    public DateTime EndUtc { get; private set; }

    public BookingStatus Status { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? CancelledAtUtc { get; private set; }

    /// <exception cref="ConflictException">The booking is already cancelled or has already started.</exception>
    public void Cancel(DateTime cancelledAtUtc)
    {
        if (Status == BookingStatus.Cancelled)
        {
            throw ConflictException.BookingAlreadyCancelled();
        }

        if (StartUtc <= cancelledAtUtc)
        {
            throw ConflictException.BookingAlreadyStarted();
        }

        Status = BookingStatus.Cancelled;
        CancelledAtUtc = cancelledAtUtc;
    }
}
