namespace MeetingRoomBooking.Core.Ports;

/// <summary>
/// What to charge for a booking: the amount the user entered, in its original currency.
/// </summary>
public sealed record PaymentRequest
{
    public PaymentRequest(int bookingId, decimal amount, string currency, string description)
    {
        BookingId = bookingId;
        Amount = amount;
        Currency = currency;
        Description = description;
    }

    public int BookingId { get; }

    public decimal Amount { get; }

    public string Currency { get; }

    public string Description { get; }
}
