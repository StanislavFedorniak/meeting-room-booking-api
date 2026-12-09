namespace MeetingRoomBooking.Core.Exceptions;

/// <summary>
/// An external provider could not be used; the message never carries provider details.
/// </summary>
public sealed class ExternalServiceException : DomainException
{
    public ExternalServiceException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }

    public static ExternalServiceException ExchangeRatesUnavailable(Exception? innerException = null) =>
        new("The exchange-rate service is unavailable. Try again later.", innerException);
}
