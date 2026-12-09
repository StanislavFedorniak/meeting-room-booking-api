using System.ComponentModel.DataAnnotations;

namespace MeetingRoomBooking.Services.Payments;

/// <summary>
/// Payment settings, bound from the <c>Payments</c> configuration section.
/// </summary>
public sealed class PaymentOptions
{
    public const string SectionName = "Payments";

    /// <summary>How long a booking of a paid room waits for payment before it expires.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "1.00:00:00")]
    public TimeSpan PendingTimeout { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>Name of the provider new payments are started with, e.g. <c>mock</c>.</summary>
    [Required]
    public string Provider { get; set; } = "mock";
}
