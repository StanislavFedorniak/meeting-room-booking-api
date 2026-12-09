using System.ComponentModel.DataAnnotations;
using MeetingRoomBooking.Api.Validation;
using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Api.Bookings;

/// <remarks>
/// Fields are nullable so that a missing value is reported as a validation error instead of a silent default.
/// </remarks>
public sealed record CreateBookingRequest
{
    public CreateBookingRequest(
        int? roomId, string? title, DateTimeOffset? start, DateTimeOffset? end, decimal? amount, string? currency)
    {
        RoomId = roomId;
        Title = title;
        Start = start;
        End = end;
        Amount = amount;
        Currency = currency;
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

    /// <summary>
    /// For a paid room only: the amount the user pays, in <see cref="Currency"/>, with at most 2 decimals.
    /// Converted to EUR, it must cover the price of the booking.
    /// </summary>
    [Range(typeof(decimal), "0.01", "1000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [MaxDecimalPlaces(2)]
    public decimal? Amount { get; init; }

    /// <summary>For a paid room only: ISO 4217 code of <see cref="Amount"/>, e.g. <c>EUR</c>, <c>USD</c>, <c>UAH</c>.</summary>
    [RegularExpression("^[A-Z]{3}$", ErrorMessage = "The currency must be an ISO 4217 code of 3 upper-case letters.")]
    public string? Currency { get; init; }
}
