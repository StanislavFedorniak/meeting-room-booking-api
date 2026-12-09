namespace MeetingRoomBooking.Core.Ports;

/// <summary>
/// Implemented by a test provider (mock) to produce notifications signed exactly as the provider would sign them.
/// </summary>
public interface IPaymentSimulator
{
    RawPaymentNotification CreateNotification(PaymentNotification notification);
}
