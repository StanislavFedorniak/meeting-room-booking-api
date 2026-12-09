using MeetingRoomBooking.Core.Enums;

namespace MeetingRoomBooking.Core.Entities;

public class User
{
    public const int EmailMaxLength = 256;
    public const int DisplayNameMaxLength = 100;

    public User(string email, string passwordHash, string displayName, UserRole role, DateTime createdAtUtc)
    {
        Email = NormalizeEmail(email);
        PasswordHash = passwordHash;
        DisplayName = displayName;
        Role = role;
        CreatedAtUtc = createdAtUtc;
    }

    public int Id { get; private set; }

    public string Email { get; private set; }

    public string PasswordHash { get; private set; }

    public string DisplayName { get; private set; }

    public UserRole Role { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
