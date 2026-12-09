namespace MeetingRoomBooking.Core.Exceptions;

/// <summary>
/// The credentials are invalid. The message is the same for an unknown email and a wrong password.
/// </summary>
public sealed class AuthenticationFailedException : DomainException
{
    public AuthenticationFailedException()
        : base("Invalid email or password.")
    {
    }
}
