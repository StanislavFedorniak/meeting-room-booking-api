using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Api.Bookings;

/// <summary>
/// The latest payment of a paid booking at the payment provider.
/// </summary>
public sealed record BookingPaymentResponse
{
    public BookingPaymentResponse(
        string provider, string reference, string status, string checkoutUrl, DateTime? completedAtUtc)
    {
        Provider = provider;
        Reference = reference;
        Status = status;
        CheckoutUrl = checkoutUrl;
        CompletedAtUtc = completedAtUtc;
    }

    public string Provider { get; }

    /// <summary>The provider's reference of the payment.</summary>
    public string Reference { get; }

    /// <summary><c>Pending</c>, <c>Succeeded</c>, <c>Failed</c> or <c>RefundRequired</c>.</summary>
    public string Status { get; }

    /// <summary>Where the user completes the payment.</summary>
    public string CheckoutUrl { get; }

    public DateTime? CompletedAtUtc { get; }

    public static BookingPaymentResponse FromEntity(Payment payment) => new(
        payment.Provider,
        payment.ProviderReference,
        payment.Status.ToString(),
        payment.CheckoutUrl,
        payment.CompletedAtUtc);
}
