using MeetingRoomBooking.Core.Enums;

namespace MeetingRoomBooking.Core.Ports;

/// <summary>
/// A verified provider notification, independent of the provider.
/// </summary>
public sealed record PaymentNotification
{
    public PaymentNotification(string providerReference, PaymentOutcome outcome, decimal amount, string currency)
    {
        ProviderReference = providerReference;
        Outcome = outcome;
        Amount = amount;
        Currency = currency;
    }

    public string ProviderReference { get; }

    public PaymentOutcome Outcome { get; }

    public decimal Amount { get; }

    public string Currency { get; }
}
