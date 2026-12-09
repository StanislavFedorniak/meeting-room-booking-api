using System.ComponentModel.DataAnnotations;

namespace MeetingRoomBooking.Services.Bookings;

/// <summary>
/// Time limits for new bookings and the expiry sweep, bound from the <c>Bookings</c> configuration section.
/// </summary>
public sealed class BookingOptions
{
    public const string SectionName = "Bookings";

    [Range(typeof(TimeSpan), "00:01:00", "1.00:00:00")]
    public TimeSpan MinDuration { get; set; } = TimeSpan.FromMinutes(15);

    [Range(typeof(TimeSpan), "00:01:00", "7.00:00:00")]
    public TimeSpan MaxDuration { get; set; } = TimeSpan.FromHours(8);

    [Range(typeof(TimeSpan), "1.00:00:00", "3650.00:00:00")]
    public TimeSpan BookingHorizon { get; set; } = TimeSpan.FromDays(90);

    /// <summary>How often overdue bookings pending payment are expired in the background.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan ExpirySweepInterval { get; set; } = TimeSpan.FromMinutes(1);
}
