namespace MeetingRoomBooking.Core.Ports;

/// <summary>
/// A notification exactly as the provider sent it; its authenticity is not checked yet.
/// </summary>
public sealed record RawPaymentNotification
{
    /// <param name="headers">Request headers; looked up case-insensitively.</param>
    public RawPaymentNotification(string body, IReadOnlyDictionary<string, string> headers)
    {
        Body = body;
        Headers = headers;
    }

    public string Body { get; }

    public IReadOnlyDictionary<string, string> Headers { get; }
}
