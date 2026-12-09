using System.ComponentModel.DataAnnotations;

namespace MeetingRoomBooking.Api.Auth;

public sealed record LoginRequest
{
    public LoginRequest(string? email, string? password)
    {
        Email = email;
        Password = password;
    }

    [Required]
    public string? Email { get; init; }

    [Required]
    public string? Password { get; init; }
}
