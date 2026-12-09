using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Services.Bookings;

/// <summary>
/// The authenticated user on whose behalf a booking operation runs.
/// </summary>
public sealed record Actor
{
    public Actor(int userId, bool isAdmin)
    {
        UserId = userId;
        IsAdmin = isAdmin;
    }

    public int UserId { get; }

    public bool IsAdmin { get; }

    public bool CanManage(Booking booking) => IsAdmin || booking.OwnerId == UserId;
}
