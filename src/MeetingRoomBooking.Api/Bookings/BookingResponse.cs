using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Enums;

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
        DateTime? paymentDueAtUtc,
        BookingChargeResponse? charge,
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
        PaymentDueAtUtc = paymentDueAtUtc;
        Charge = charge;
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

    /// <summary>When payment must be completed by; set only while the booking is pending payment.</summary>
    public DateTime? PaymentDueAtUtc { get; }

    /// <summary>Price and converted amount of a paid booking; <c>null</c> for a free one.</summary>
    public BookingChargeResponse? Charge { get; }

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
        booking.Status == BookingStatus.PendingPayment ? booking.PaymentDueAtUtc : null,
        booking.Charge is { } charge ? BookingChargeResponse.FromCharge(charge) : null,
        booking.OwnerId == currentUserId);
}
