using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Core.Ports;
using MeetingRoomBooking.Services.Bookings;

namespace MeetingRoomBooking.Services.Payments;

public interface IPaymentService
{
    /// <summary>
    /// Starts the payment of a just-created booking pending payment with the active provider.
    /// If the provider cannot be used, the booking is marked as payment failed so it frees its slot.
    /// </summary>
    /// <exception cref="Core.Exceptions.ExternalServiceException">The provider is unavailable.</exception>
    Task<Payment> StartAsync(Booking booking, CancellationToken cancellationToken);

    /// <summary>
    /// Verifies a provider notification and applies it to the payment and its booking in one transaction.
    /// Repeated notifications are recorded and change nothing.
    /// </summary>
    /// <exception cref="Core.Exceptions.NotFoundException">The provider or the payment is unknown.</exception>
    /// <exception cref="Core.Exceptions.InvalidPaymentNotificationException">
    /// The signature is invalid or the notification is malformed.
    /// </exception>
    /// <exception cref="Core.Exceptions.ConflictException">The payment or booking was changed concurrently.</exception>
    Task HandleNotificationAsync(string provider, RawPaymentNotification notification, CancellationToken cancellationToken);

    /// <summary>
    /// Sends a signed notification for the actor's payment through <see cref="HandleNotificationAsync"/>, as the
    /// provider would; only providers that support simulation (mock). Returns the booking afterwards.
    /// </summary>
    /// <exception cref="Core.Exceptions.NotFoundException">
    /// The provider cannot simulate payments, or the payment is unknown or belongs to another user.
    /// </exception>
    Task<Booking> SimulateAsync(
        string provider, string providerReference, PaymentOutcome outcome, Actor actor, CancellationToken cancellationToken);
}
