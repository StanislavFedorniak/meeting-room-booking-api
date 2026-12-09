namespace MeetingRoomBooking.Core.Exceptions;

/// <summary>
/// Base type for expected failures of the domain rules; the API translates them into ProblemDetails.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message)
        : base(message)
    {
    }

    protected DomainException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
