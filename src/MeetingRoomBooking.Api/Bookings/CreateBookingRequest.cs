using System.ComponentModel.DataAnnotations;
using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Api.Bookings;

/// <remarks>
/// Fields are nullable so that a missing value is reported as a validation error instead of a silent default.
/// </remarks>
public sealed record CreateBookingRequest
{
    public CreateBookingRequest(int? roomId, string? title, DateTimeOffset? start, DateTimeOffset? end)
    {
        RoomId = roomId;
        Title = title;
        Start = start;
        End = end;
    }

    [Required]
    [Range(1, int.MaxValue)]
    public int? RoomId { get; init; }

    [Required]
    [MaxLength(Booking.TitleMaxLength)]
    public string? Title { get; init; }

    /// <summary>ISO 8601 date-time with an explicit offset or <c>Z</c>.</summary>
    [Required]
    public DateTimeOffset? Start { get; init; }

    /// <summary>ISO 8601 date-time with an explicit offset or <c>Z</c>; must be after <see cref="Start"/>.</summary>
    [Required]
    public DateTimeOffset? End { get; init; }
}
