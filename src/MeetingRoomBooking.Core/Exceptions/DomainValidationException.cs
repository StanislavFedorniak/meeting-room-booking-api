namespace MeetingRoomBooking.Core.Exceptions;

/// <summary>
/// A business rule rejected the input; <see cref="Errors"/> maps field names to messages.
/// </summary>
public sealed class DomainValidationException : DomainException
{
    public DomainValidationException(string field, string message)
        : base(message)
    {
        Errors = new Dictionary<string, string[]> { [field] = [message] };
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
