using System.ComponentModel.DataAnnotations;

namespace MeetingRoomBooking.Integrations.ExchangeRates;

/// <summary>
/// Exchange-rate provider settings, bound from the <c>ExchangeRates</c> configuration section.
/// </summary>
public sealed class ExchangeRateOptions
{
    public const string SectionName = "ExchangeRates";

    /// <summary>Base URL of the Frankfurter API, ending with a slash.</summary>
    [Required]
    [Url]
    public string BaseUrl { get; set; } = "https://api.frankfurter.dev/";

    /// <summary>Timeout of one request attempt; failed attempts are retried by the resilience handler.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:01:00")]
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(5);
}
