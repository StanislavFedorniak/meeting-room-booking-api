namespace MeetingRoomBooking.Core.Ports;

/// <summary>
/// A payment started at the provider: its reference and where the user completes it.
/// </summary>
public sealed record PaymentSession
{
    public PaymentSession(string providerReference, string checkoutUrl)
    {
        ProviderReference = providerReference;
        CheckoutUrl = checkoutUrl;
    }

    public string ProviderReference { get; }

    public string CheckoutUrl { get; }
}
