using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Api.Bookings;

public sealed record BookingResponse
{
    public BookingResponse(
        int id,
        int roomId,
        string title,
        DateTime startUtc,
        DateTime endUtc,
        string status,
        DateTime createdAtUtc,
        DateTime? cancelledAtUtc,
        bool isMine)
    {
        Id = id;
        RoomId = roomId;
        Title = title;
        StartUtc = startUtc;
        EndUtc = endUtc;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        CancelledAtUtc = cancelledAtUtc;
        IsMine = isMine;
    }

    public int Id { get; }

    public int RoomId { get; }

    public string Title { get; }

    public DateTime StartUtc { get; }

    public DateTime EndUtc { get; }

    public string Status { get; }

    public DateTime CreatedAtUtc { get; }

    public DateTime? CancelledAtUtc { get; }

    /// <summary>Whether the current user owns the booking; the owner's identity is never exposed.</summary>
    public bool IsMine { get; }

    public static BookingResponse FromEntity(Booking booking, int currentUserId) => new(
        booking.Id,
        booking.RoomId,
        booking.Title,
        booking.StartUtc,
        booking.EndUtc,
        booking.Status.ToString(),
        booking.CreatedAtUtc,
        booking.CancelledAtUtc,
        booking.OwnerId == currentUserId);
}
