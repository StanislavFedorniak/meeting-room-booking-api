using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Api.Bookings;

/// <summary>
/// Price of a paid booking and the amount the user entered, converted to EUR:
/// <c>amount × exchangeRate</c>, rounded to 2 decimals (banker's rounding), equals <c>amountEur</c>.
/// </summary>
public sealed record BookingChargeResponse
{
    public BookingChargeResponse(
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

    /// <summary>EUR per one unit of <see cref="Currency"/>.</summary>
    public decimal ExchangeRate { get; }

    /// <summary>The date the provider published the rate for.</summary>
    public DateOnly ExchangeRateDate { get; }

    public static BookingChargeResponse FromCharge(BookingCharge charge) => new(
        charge.PriceEur, charge.Amount, charge.Currency, charge.AmountEur, charge.ExchangeRate, charge.ExchangeRateDate);
}
