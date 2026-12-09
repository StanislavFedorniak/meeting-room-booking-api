namespace MeetingRoomBooking.Api.Security;

public sealed record AccessToken
{
    public AccessToken(string value, DateTime expiresAtUtc)
    {
        Value = value;
        ExpiresAtUtc = expiresAtUtc;
    }

    public string Value { get; }

    public DateTime ExpiresAtUtc { get; }
}
