namespace MeetingRoomBooking.Core.Exceptions;

public sealed class ConflictException : DomainException
{
    public ConflictException(string message)
        : base(message)
    {
    }

    public static ConflictException BookingOverlap() =>
        new("The room already has an active booking that overlaps the requested time range.");

    public static ConflictException BookingAlreadyCancelled() =>
        new("The booking is already cancelled.");

    public static ConflictException BookingAlreadyStarted() =>
        new("The booking has already started and can no longer be cancelled.");

    public static ConflictException BookingModifiedConcurrently() =>
        new("The booking was changed by another request. Reload it and try again.");

    public static ConflictException EmailAlreadyRegistered() =>
        new("A user with this email is already registered.");
}
