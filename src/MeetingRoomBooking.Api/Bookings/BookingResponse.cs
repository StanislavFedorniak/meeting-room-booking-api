using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Services.Bookings;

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
        BookingPaymentResponse? payment,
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
        Payment = payment;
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

    /// <summary>
    /// The latest payment of a paid booking; returned only for a single booking of the current user
    /// (create, get by id), otherwise <c>null</c>.
    /// </summary>
    public BookingPaymentResponse? Payment { get; }

    /// <summary>Whether the current user owns the booking; the owner's identity is never exposed.</summary>
    public bool IsMine { get; }

    public static BookingResponse FromDetails(BookingDetails details, int currentUserId) =>
        FromEntity(details.Booking, currentUserId, details.Payment);

    public static BookingResponse FromEntity(Booking booking, int currentUserId, Payment? payment = null) => new(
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
        payment is null ? null : BookingPaymentResponse.FromEntity(payment),
        booking.OwnerId == currentUserId);
}
