using System.ComponentModel.DataAnnotations;

namespace MeetingRoomBooking.Integrations.Payments;

/// <summary>
/// Mock payment provider settings, bound from the <c>Payments:Mock</c> configuration section.
/// </summary>
public sealed class MockPaymentOptions
{
    public const string SectionName = "Payments:Mock";

    /// <summary>HMAC-SHA256 key notifications are signed with.</summary>
    [Required]
    [MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Base of the (fake) checkout URL returned for a payment, ending with a slash.</summary>
    [Required]
    [Url]
    public string CheckoutBaseUrl { get; set; } = "https://payments.mock.local/checkout/";
}
