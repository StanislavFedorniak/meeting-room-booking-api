using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Core.Ports;

namespace MeetingRoomBooking.Core.Entities;

/// <summary>
/// One payment attempt for a paid booking at a payment provider.
/// </summary>
public class Payment
{
    public const int ProviderMaxLength = 32;
    public const int ProviderReferenceMaxLength = 100;
    public const int CheckoutUrlMaxLength = 500;

    private readonly List<PaymentNotificationRecord> _notifications = [];

    /// <exception cref="ArgumentException">The booking is free.</exception>
    public Payment(Booking booking, string provider, string providerReference, string checkoutUrl, DateTime createdAtUtc)
    {
        var charge = booking.Charge
            ?? throw new ArgumentException("Only a booking of a paid room can be paid.", nameof(booking));

        BookingId = booking.Id;
        Booking = booking;
        Provider = provider;
        ProviderReference = providerReference;
        CheckoutUrl = checkoutUrl;
        Amount = charge.Amount;
        Currency = charge.Currency;
        AmountEur = charge.AmountEur;
        CreatedAtUtc = createdAtUtc;
        Status = PaymentStatus.Pending;
    }

    private Payment(
        int bookingId,
        string provider,
        string providerReference,
        string checkoutUrl,
        decimal amount,
        string currency,
        decimal amountEur,
        DateTime createdAtUtc)
    {
        BookingId = bookingId;
        Provider = provider;
        ProviderReference = providerReference;
        CheckoutUrl = checkoutUrl;
        Amount = amount;
        Currency = currency;
        AmountEur = amountEur;
        CreatedAtUtc = createdAtUtc;
    }

    public int Id { get; private set; }

    public int BookingId { get; private set; }

    public Booking Booking { get; private set; } = null!;

    public string Provider { get; private set; }

    public string ProviderReference { get; private set; }

    public string CheckoutUrl { get; private set; }

    public PaymentStatus Status { get; private set; }

    /// <summary>The amount charged, in <see cref="Currency"/>: what the user entered for the booking.</summary>
    public decimal Amount { get; private set; }

    public string Currency { get; private set; }

    public decimal AmountEur { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? CompletedAtUtc { get; private set; }

    public IReadOnlyCollection<PaymentNotificationRecord> Notifications => _notifications;

    /// <summary>
    /// Records a verified notification and, if the payment is still pending, applies it to the payment and its
    /// booking (which must be loaded). Repeated notifications are recorded but change nothing.
    /// A success confirms the booking only while it is pending payment and not overdue, and only for the charged
    /// amount; otherwise the money is marked for refund.
    /// </summary>
    public void ApplyNotification(PaymentNotification notification, DateTime receivedAtUtc)
    {
        var applies = Status == PaymentStatus.Pending;
        _notifications.Add(new PaymentNotificationRecord(
            notification.Outcome, notification.Amount, notification.Currency, receivedAtUtc, applies));

        if (!applies)
        {
            return;
        }

        CompletedAtUtc = receivedAtUtc;
        var bookingPending = Booking.Status == BookingStatus.PendingPayment;

        if (notification.Outcome == PaymentOutcome.Failed)
        {
            Status = PaymentStatus.Failed;
            if (bookingPending)
            {
                Booking.FailPayment();
            }

            return;
        }

        if (notification.Amount != Amount || notification.Currency != Currency)
        {
            Status = PaymentStatus.RefundRequired;
            if (bookingPending)
            {
                Booking.FailPayment();
            }

            return;
        }

        if (!bookingPending)
        {
            Status = PaymentStatus.RefundRequired;
            return;
        }

        if (Booking.PaymentDueAtUtc <= receivedAtUtc)
        {
            Booking.Expire(receivedAtUtc);
            Status = PaymentStatus.RefundRequired;
            return;
        }

        Booking.Confirm();
        Status = PaymentStatus.Succeeded;
    }
}
