using MeetingRoomBooking.Api.Users;

namespace MeetingRoomBooking.Api.Auth;

public sealed record LoginResponse
{
    public LoginResponse(string accessToken, DateTime expiresAtUtc, UserResponse user)
    {
        AccessToken = accessToken;
        ExpiresAtUtc = expiresAtUtc;
        User = user;
    }

    public string AccessToken { get; }

    public string TokenType { get; } = "Bearer";

    public DateTime ExpiresAtUtc { get; }

    public UserResponse User { get; }
}
