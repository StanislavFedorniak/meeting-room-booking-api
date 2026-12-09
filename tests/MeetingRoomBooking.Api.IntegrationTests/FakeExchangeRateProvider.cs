using System.Collections.Concurrent;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Ports;

namespace MeetingRoomBooking.Api.IntegrationTests;

/// <summary>
/// Replaces Frankfurter in tests: rates are set by the test, and the provider can be made unavailable.
/// </summary>
public sealed class FakeExchangeRateProvider : IExchangeRateProvider
{
    public static readonly DateOnly RateDate = new(2026, 11, 30);

    private readonly ConcurrentDictionary<string, decimal> _rates = new();
    private int _calls;

    public bool IsUnavailable { get; set; }

    public int Calls => _calls;

    public void SetRate(string currency, decimal rate) => _rates[currency] = rate;

    public void Reset()
    {
        _rates.Clear();
        IsUnavailable = false;
        Interlocked.Exchange(ref _calls, 0);
    }

    public Task<ExchangeRate?> GetRateToEurAsync(string currency, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);

        if (IsUnavailable)
        {
            throw ExternalServiceException.ExchangeRatesUnavailable();
        }

        return Task.FromResult(_rates.TryGetValue(currency, out var rate)
            ? new ExchangeRate(currency, rate, RateDate)
            : null);
    }
}
