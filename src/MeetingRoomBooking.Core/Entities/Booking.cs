using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Core.Exceptions;

namespace MeetingRoomBooking.Core.Entities;

public class Booking
{
    public const int TitleMaxLength = 200;

    /// <param name="charge">The price and converted amount of a paid booking; <c>null</c> for a free one.</param>
    /// <param name="paymentDueAtUtc">
    /// When payment must be completed by; <c>null</c> for a booking that needs no payment and is confirmed at once.
    /// </param>
    /// <exception cref="ArgumentException">Only one of <paramref name="charge"/> and <paramref name="paymentDueAtUtc"/> is set.</exception>
    public Booking(
        int roomId,
        int ownerId,
        string title,
        DateTime startUtc,
        DateTime endUtc,
        DateTime createdAtUtc,
        BookingCharge? charge,
        DateTime? paymentDueAtUtc)
        : this(roomId, ownerId, title, startUtc, endUtc, createdAtUtc)
    {
        if ((charge is null) != (paymentDueAtUtc is null))
        {
            throw new ArgumentException("A paid booking needs both a charge and a payment deadline; a free one needs neither.");
        }

        PaymentDueAtUtc = paymentDueAtUtc;
        Status = paymentDueAtUtc is null ? BookingStatus.Confirmed : BookingStatus.PendingPayment;

        if (charge is not null)
        {
            PriceEur = charge.PriceEur;
            Amount = charge.Amount;
            Currency = charge.Currency;
            AmountEur = charge.AmountEur;
            ExchangeRate = charge.ExchangeRate;
            ExchangeRateDate = charge.ExchangeRateDate;
        }
    }

    private Booking(int roomId, int ownerId, string title, DateTime startUtc, DateTime endUtc, DateTime createdAtUtc)
    {
        RoomId = roomId;
        OwnerId = ownerId;
        Title = title;
        StartUtc = startUtc;
        EndUtc = endUtc;
        CreatedAtUtc = createdAtUtc;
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

    public DateTime? PaymentDueAtUtc { get; private set; }

    /// <summary>Price of the booking in EUR at creation time; <c>null</c> for a free booking.</summary>
    public decimal? PriceEur { get; private set; }

    /// <summary>The amount the user entered, in <see cref="Currency"/>.</summary>
    public decimal? Amount { get; private set; }

    public string? Currency { get; private set; }

    /// <summary><see cref="Amount"/> converted to EUR with <see cref="ExchangeRate"/>, rounded to 2 decimals.</summary>
    public decimal? AmountEur { get; private set; }

    /// <summary>EUR per one unit of <see cref="Currency"/>.</summary>
    public decimal? ExchangeRate { get; private set; }

    public DateOnly? ExchangeRateDate { get; private set; }

    public BookingCharge? Charge =>
        PriceEur is { } priceEur
            ? new BookingCharge(priceEur, Amount!.Value, Currency!, AmountEur!.Value, ExchangeRate!.Value, ExchangeRateDate!.Value)
            : null;

    /// <summary>Whether the booking occupies its time slot: confirmed, or pending payment.</summary>
    public bool HoldsSlot => Status is BookingStatus.Confirmed or BookingStatus.PendingPayment;

    /// <exception cref="ConflictException">The booking is not waiting for payment.</exception>
    public void Confirm()
    {
        EnsurePendingPayment("confirmed");
        Status = BookingStatus.Confirmed;
    }

    /// <exception cref="ConflictException">The booking is not waiting for payment.</exception>
    public void FailPayment()
    {
        EnsurePendingPayment("marked as payment failed");
        Status = BookingStatus.PaymentFailed;
    }

    /// <exception cref="ConflictException">The booking is not waiting for payment or its payment is not due yet.</exception>
    public void Expire(DateTime nowUtc)
    {
        EnsurePendingPayment("expired");

        if (PaymentDueAtUtc > nowUtc)
        {
            throw ConflictException.BookingPaymentNotDueYet();
        }

        Status = BookingStatus.Expired;
    }

    /// <exception cref="ConflictException">
    /// The booking is already cancelled, no longer holds its slot, or has already started.
    /// </exception>
    public void Cancel(DateTime cancelledAtUtc)
    {
        if (Status == BookingStatus.Cancelled)
        {
            throw ConflictException.BookingAlreadyCancelled();
        }

        if (!HoldsSlot)
        {
            throw ConflictException.BookingStatusTransitionNotAllowed(Status, "cancelled");
        }

        if (StartUtc <= cancelledAtUtc)
        {
            throw ConflictException.BookingAlreadyStarted();
        }

        Status = BookingStatus.Cancelled;
        CancelledAtUtc = cancelledAtUtc;
    }

    private void EnsurePendingPayment(string action)
    {
        if (Status != BookingStatus.PendingPayment)
        {
            throw ConflictException.BookingStatusTransitionNotAllowed(Status, action);
        }
    }
}
