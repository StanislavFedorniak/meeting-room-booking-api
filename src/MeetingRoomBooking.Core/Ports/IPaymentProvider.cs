using MeetingRoomBooking.Core.Exceptions;

namespace MeetingRoomBooking.Core.Ports;

/// <summary>
/// A payment provider: starts payments and verifies the notifications it sends about them.
/// </summary>
public interface IPaymentProvider
{
    /// <summary>The provider's key in configuration and in the notification route, e.g. <c>mock</c>.</summary>
    string Name { get; }

    /// <exception cref="ExternalServiceException">The provider is unavailable or rejected the request.</exception>
    Task<PaymentSession> StartPaymentAsync(PaymentRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Verifies the signature of a notification and reads it.
    /// </summary>
    /// <exception cref="InvalidPaymentNotificationException">The signature is invalid or the body is malformed.</exception>
    PaymentNotification ParseNotification(RawPaymentNotification notification);
}
