namespace MeetingRoomBooking.Core.Exceptions;

/// <summary>
/// The user is authenticated but not allowed to perform the action.
/// </summary>
public sealed class ForbiddenException : DomainException
{
    public ForbiddenException(string message)
        : base(message)
    {
    }

    public static ForbiddenException NotBookingOwner() =>
        new("Only the owner of the booking or an administrator can change it.");
}
