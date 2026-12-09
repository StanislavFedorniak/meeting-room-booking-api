using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Api.Users;

public sealed record UserResponse
{
    public UserResponse(int id, string email, string displayName, string role)
    {
        Id = id;
        Email = email;
        DisplayName = displayName;
        Role = role;
    }

    public int Id { get; }

    public string Email { get; }

    public string DisplayName { get; }

    public string Role { get; }

    public static UserResponse FromEntity(User user) => new(
        user.Id,
        user.Email,
        user.DisplayName,
        user.Role.ToString());
}
