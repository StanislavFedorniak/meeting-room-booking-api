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
}
