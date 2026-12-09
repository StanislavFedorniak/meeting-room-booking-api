using MeetingRoomBooking.Core.Enums;

namespace MeetingRoomBooking.Core.Exceptions;

public sealed class ConflictException : DomainException
{
    public ConflictException(string message)
        : base(message)
    {
    }

    public static ConflictException BookingOverlap() =>
        new("The room is already booked or held for payment for part of the requested time range.");

    public static ConflictException BookingAlreadyCancelled() =>
        new("The booking is already cancelled.");

    public static ConflictException BookingStatusTransitionNotAllowed(BookingStatus status, string action) =>
        new($"A booking in status {status} cannot be {action}.");

    public static ConflictException BookingPaymentNotDueYet() =>
        new("The booking's payment is not due yet.");

    public static ConflictException BookingAlreadyStarted() =>
        new("The booking has already started and can no longer be cancelled.");

    public static ConflictException BookingModifiedConcurrently() =>
        new("The booking was changed by another request. Reload it and try again.");

    public static ConflictException PaymentModifiedConcurrently() =>
        new("The payment or its booking was changed by another request. Retry the notification.");

    public static ConflictException EmailAlreadyRegistered() =>
        new("A user with this email is already registered.");
}
