using Microsoft.IdentityModel.JsonWebTokens;

namespace MeetingRoomBooking.Api.Security;

/// <summary>
/// Claim names carried by the access token; inbound claim mapping is disabled, so they are read as issued.
/// </summary>
internal static class AuthClaimTypes
{
    public const string UserId = JwtRegisteredClaimNames.Sub;
    public const string Email = JwtRegisteredClaimNames.Email;
    public const string Role = "role";
}
