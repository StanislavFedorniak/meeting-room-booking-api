namespace MeetingRoomBooking.Services.Bookings;

public sealed record CreateBookingInput
{
    public CreateBookingInput(
        int roomId, string title, DateTime startUtc, DateTime endUtc, decimal? amount, string? currency)
    {
        RoomId = roomId;
        Title = title;
        StartUtc = startUtc;
        EndUtc = endUtc;
        Amount = amount;
        Currency = currency;
    }

    public int RoomId { get; }

    public string Title { get; }

    public DateTime StartUtc { get; }

    public DateTime EndUtc { get; }

    /// <summary>The amount the user pays for a paid room, in <see cref="Currency"/>; <c>null</c> for a free room.</summary>
    public decimal? Amount { get; }

    /// <summary>ISO 4217 code of <see cref="Amount"/>.</summary>
    public string? Currency { get; }
}
