using System.ComponentModel.DataAnnotations;
using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Api.Auth;

public sealed record RegisterRequest
{
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;

    public RegisterRequest(string? email, string? password, string? displayName)
    {
        Email = email;
        Password = password;
        DisplayName = displayName;
    }

    [Required]
    [EmailAddress]
    [MaxLength(User.EmailMaxLength)]
    public string? Email { get; init; }

    [Required]
    [StringLength(PasswordMaxLength, MinimumLength = PasswordMinLength)]
    public string? Password { get; init; }

    [Required]
    [MaxLength(User.DisplayNameMaxLength)]
    public string? DisplayName { get; init; }
}
