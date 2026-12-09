namespace MeetingRoomBooking.Core.Entities;

/// <summary>
/// What a paid booking costs and the amount the user entered, converted to EUR:
/// <c>Money.Round(Amount × ExchangeRate) = AmountEur</c>.
/// </summary>
public sealed record BookingCharge
{
    public BookingCharge(
        decimal priceEur, decimal amount, string currency, decimal amountEur, decimal exchangeRate, DateOnly exchangeRateDate)
    {
        PriceEur = priceEur;
        Amount = amount;
        Currency = currency;
        AmountEur = amountEur;
        ExchangeRate = exchangeRate;
        ExchangeRateDate = exchangeRateDate;
    }

    public decimal PriceEur { get; }

    public decimal Amount { get; }

    public string Currency { get; }

    public decimal AmountEur { get; }

    public decimal ExchangeRate { get; }

    public DateOnly ExchangeRateDate { get; }
}
