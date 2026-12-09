using System.Globalization;
using MeetingRoomBooking.Core.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MeetingRoomBooking.Api.Security;

/// <summary>
/// Issues HMAC-SHA256 signed access tokens for authenticated users.
/// </summary>
public sealed class JwtTokenIssuer
{
    private readonly JsonWebTokenHandler _tokenHandler = new();
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;

    public JwtTokenIssuer(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public AccessToken Issue(User user)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var expiresAtUtc = nowUtc + _options.AccessTokenLifetime;

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = nowUtc,
            NotBefore = nowUtc,
            Expires = expiresAtUtc,
            Claims = new Dictionary<string, object>
            {
                [AuthClaimTypes.UserId] = user.Id.ToString(CultureInfo.InvariantCulture),
                [AuthClaimTypes.Email] = user.Email,
                [AuthClaimTypes.Role] = user.Role.ToString(),
            },
            SigningCredentials = new SigningCredentials(_options.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
        };

        return new AccessToken(_tokenHandler.CreateToken(descriptor), expiresAtUtc);
    }
}
