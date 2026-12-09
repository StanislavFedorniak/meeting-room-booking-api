using MeetingRoomBooking.Core;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Ports;

namespace MeetingRoomBooking.Services.Pricing;

internal sealed class CurrencyConverter : ICurrencyConverter
{
    private readonly IExchangeRateProvider _exchangeRateProvider;
    private readonly TimeProvider _timeProvider;

    public CurrencyConverter(IExchangeRateProvider exchangeRateProvider, TimeProvider timeProvider)
    {
        _exchangeRateProvider = exchangeRateProvider;
        _timeProvider = timeProvider;
    }

    public async Task<ConvertedAmount> ConvertToEurAsync(
        decimal amount, string currency, CancellationToken cancellationToken)
    {
        if (currency == Money.Eur)
        {
            return new ConvertedAmount(Money.Round(amount), 1m, DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime));
        }

        var rate = await _exchangeRateProvider.GetRateToEurAsync(currency, cancellationToken)
            ?? throw new DomainValidationException("currency", $"Currency {currency} is not supported.");

        return new ConvertedAmount(Money.Round(amount * rate.Rate), rate.Rate, rate.Date);
    }
}
