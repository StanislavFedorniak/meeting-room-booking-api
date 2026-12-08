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
        DateTime? cancelledAtUtc)
    {
        Id = id;
        RoomId = roomId;
        Title = title;
        StartUtc = startUtc;
        EndUtc = endUtc;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        CancelledAtUtc = cancelledAtUtc;
    }

    public int Id { get; }

    public int RoomId { get; }

    public string Title { get; }

    public DateTime StartUtc { get; }

    public DateTime EndUtc { get; }

    public string Status { get; }

    public DateTime CreatedAtUtc { get; }

    public DateTime? CancelledAtUtc { get; }

    public static BookingResponse FromEntity(Booking booking) => new(
        booking.Id,
        booking.RoomId,
        booking.Title,
        booking.StartUtc,
        booking.EndUtc,
        booking.Status.ToString(),
        booking.CreatedAtUtc,
        booking.CancelledAtUtc);
}
