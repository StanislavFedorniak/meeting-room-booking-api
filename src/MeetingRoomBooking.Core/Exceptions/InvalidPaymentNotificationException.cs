namespace MeetingRoomBooking.Core.Exceptions;

/// <summary>
/// A payment notification failed signature verification or could not be read; it is rejected without side effects.
/// </summary>
public sealed class InvalidPaymentNotificationException : DomainException
{
    public InvalidPaymentNotificationException(string message)
        : base(message)
    {
    }

    public static InvalidPaymentNotificationException InvalidSignature() =>
        new("The payment notification signature is missing or invalid.");

    public static InvalidPaymentNotificationException Malformed() =>
        new("The payment notification is malformed.");
}
