using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MeetingRoomBooking.Api.Security;

/// <summary>
/// Validates incoming tokens with the same key, issuer, audience and clock that <see cref="JwtTokenIssuer"/> uses.
/// </summary>
internal sealed class ConfigureJwtBearerOptions : IConfigureNamedOptions<JwtBearerOptions>
{
    private readonly JwtOptions _jwtOptions;
    private readonly TimeProvider _timeProvider;

    public ConfigureJwtBearerOptions(IOptions<JwtOptions> jwtOptions, TimeProvider timeProvider)
    {
        _jwtOptions = jwtOptions.Value;
        _timeProvider = timeProvider;
    }

    public void Configure(string? name, JwtBearerOptions options)
    {
        if (name == JwtBearerDefaults.AuthenticationScheme)
        {
            Configure(options);
        }
    }

    public void Configure(JwtBearerOptions options)
    {
        options.MapInboundClaims = false;
        options.TimeProvider = _timeProvider;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = _jwtOptions.Issuer,
            ValidAudience = _jwtOptions.Audience,
            IssuerSigningKey = _jwtOptions.CreateSigningKey(),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = AuthClaimTypes.UserId,
            RoleClaimType = AuthClaimTypes.Role,
            LifetimeValidator = ValidateLifetime,
        };
    }

    private bool ValidateLifetime(
        DateTime? notBefore, DateTime? expires, SecurityToken securityToken, TokenValidationParameters parameters)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        return expires is not null && nowUtc < expires && (notBefore is null || notBefore <= nowUtc);
    }
}
