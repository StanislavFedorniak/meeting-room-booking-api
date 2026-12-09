namespace MeetingRoomBooking.Core.Ports;

/// <summary>
/// How many EUR one unit of <see cref="Currency"/> is worth, as published for <see cref="Date"/>.
/// </summary>
public sealed record ExchangeRate
{
    public ExchangeRate(string currency, decimal rate, DateOnly date)
    {
        Currency = currency;
        Rate = rate;
        Date = date;
    }

    public string Currency { get; }

    public decimal Rate { get; }

    public DateOnly Date { get; }
}
