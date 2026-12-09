using MeetingRoomBooking.Core.Enums;

namespace MeetingRoomBooking.Core.Entities;

/// <summary>
/// A verified notification received for a <see cref="Payment"/>, kept as an audit log.
/// </summary>
public class PaymentNotificationRecord
{
    public PaymentNotificationRecord(
        PaymentOutcome outcome, decimal amount, string currency, DateTime receivedAtUtc, bool applied)
    {
        Outcome = outcome;
        Amount = amount;
        Currency = currency;
        ReceivedAtUtc = receivedAtUtc;
        Applied = applied;
    }

    public int Id { get; private set; }

    public int PaymentId { get; private set; }

    public PaymentOutcome Outcome { get; private set; }

    public decimal Amount { get; private set; }

    public string Currency { get; private set; }

    public DateTime ReceivedAtUtc { get; private set; }

    /// <summary>Whether this notification changed the payment; <c>false</c> for a repeated one.</summary>
    public bool Applied { get; private set; }
}
