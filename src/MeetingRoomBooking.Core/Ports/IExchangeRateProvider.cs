using MeetingRoomBooking.Core.Exceptions;

namespace MeetingRoomBooking.Core.Ports;

/// <summary>
/// Source of exchange rates to EUR.
/// </summary>
public interface IExchangeRateProvider
{
    /// <param name="currency">ISO 4217 code in upper case.</param>
    /// <returns>The latest rate, or <c>null</c> when the provider does not support the currency.</returns>
    /// <exception cref="ExternalServiceException">The provider is unavailable or returned an unusable response.</exception>
    Task<ExchangeRate?> GetRateToEurAsync(string currency, CancellationToken cancellationToken);
}
