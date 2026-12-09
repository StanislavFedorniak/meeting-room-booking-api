namespace MeetingRoomBooking.Services.Users;

public sealed record RegisterUserInput
{
    public RegisterUserInput(string email, string password, string displayName)
    {
        Email = email;
        Password = password;
        DisplayName = displayName;
    }

    public string Email { get; }

    public string Password { get; }

    public string DisplayName { get; }
}
