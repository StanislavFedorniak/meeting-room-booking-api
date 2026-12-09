using MeetingRoomBooking.Core.Exceptions;

namespace MeetingRoomBooking.Services.Pricing;

public interface ICurrencyConverter
{
    /// <exception cref="DomainValidationException">The currency is not supported.</exception>
    /// <exception cref="ExternalServiceException">The exchange-rate provider is unavailable.</exception>
    Task<ConvertedAmount> ConvertToEurAsync(decimal amount, string currency, CancellationToken cancellationToken);
}
