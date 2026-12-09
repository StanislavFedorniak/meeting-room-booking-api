using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Services.Users;

public interface IUserService
{
    /// <exception cref="Core.Exceptions.NotFoundException">The user does not exist.</exception>
    Task<User> GetByIdAsync(int id, CancellationToken cancellationToken);
}
