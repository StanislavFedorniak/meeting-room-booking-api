using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Ports;
using MeetingRoomBooking.Core.Repositories;
using MeetingRoomBooking.Services.Bookings;

namespace MeetingRoomBooking.Services.Payments;

internal sealed class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IBookingRepository _bookingRepository;
    private readonly PaymentProviderResolver _providers;
    private readonly TimeProvider _timeProvider;

    public PaymentService(
        IPaymentRepository paymentRepository,
        IBookingRepository bookingRepository,
        PaymentProviderResolver providers,
        TimeProvider timeProvider)
    {
        _paymentRepository = paymentRepository;
        _bookingRepository = bookingRepository;
        _providers = providers;
        _timeProvider = timeProvider;
    }

    public async Task<Payment> StartAsync(Booking booking, CancellationToken cancellationToken)
    {
        var charge = booking.Charge
            ?? throw new ArgumentException("Only a booking of a paid room can be paid.", nameof(booking));
        var provider = _providers.GetActive();

        PaymentSession session;
        try
        {
            session = await provider.StartPaymentAsync(
                new PaymentRequest(booking.Id, charge.Amount, charge.Currency, booking.Title), cancellationToken);
        }
        catch (ExternalServiceException)
        {
            booking.FailPayment();
            await _bookingRepository.UpdateAsync(booking, CancellationToken.None);
            throw;
        }

        var payment = new Payment(
            booking, provider.Name, session.ProviderReference, session.CheckoutUrl, _timeProvider.GetUtcNow().UtcDateTime);
        await _paymentRepository.AddAsync(payment, cancellationToken);

        return payment;
    }

    public async Task HandleNotificationAsync(
        string provider, RawPaymentNotification notification, CancellationToken cancellationToken)
    {
        var paymentProvider = _providers.Find(provider) ?? throw ProviderNotFound(provider);
        var parsed = paymentProvider.ParseNotification(notification);

        var payment = await _paymentRepository.GetByReferenceForUpdateAsync(
                paymentProvider.Name, parsed.ProviderReference, cancellationToken)
            ?? throw PaymentNotFound(parsed.ProviderReference);

        payment.ApplyNotification(parsed, _timeProvider.GetUtcNow().UtcDateTime);

        await _paymentRepository.UpdateAsync(payment, cancellationToken);
    }

    public async Task<Booking> SimulateAsync(
        string provider, string providerReference, PaymentOutcome outcome, Actor actor, CancellationToken cancellationToken)
    {
        var simulator = _providers.FindSimulator(provider) ?? throw ProviderNotFound(provider);

        var payment = await _paymentRepository.GetByReferenceAsync(provider, providerReference, cancellationToken);
        if (payment is null || !actor.CanManage(payment.Booking))
        {
            throw PaymentNotFound(providerReference);
        }

        var notification = simulator.CreateNotification(
            new PaymentNotification(providerReference, outcome, payment.Amount, payment.Currency));
        await HandleNotificationAsync(provider, notification, cancellationToken);

        return await _bookingRepository.GetByIdAsync(payment.BookingId, cancellationToken)
            ?? throw new InvalidOperationException($"Booking {payment.BookingId} of payment {payment.Id} is missing.");
    }

    private static NotFoundException ProviderNotFound(string provider) =>
        new($"Payment provider '{provider}' was not found.");

    private static NotFoundException PaymentNotFound(string providerReference) =>
        new($"Payment '{providerReference}' was not found.");
}
