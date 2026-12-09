using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Ports;
using Microsoft.AspNetCore.Identity;

namespace MeetingRoomBooking.Integrations.Security;

/// <summary>
/// Adapts ASP.NET Core Identity's <see cref="PasswordHasher{TUser}"/> (PBKDF2) to the <see cref="IPasswordHasher"/> port.
/// </summary>
internal sealed class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _passwordHasher = new();

    public string Hash(string password) => _passwordHasher.HashPassword(null!, password);

    public bool Verify(string passwordHash, string password) =>
        _passwordHasher.VerifyHashedPassword(null!, passwordHash, password) != PasswordVerificationResult.Failed;
}
