using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Repositories;

namespace MeetingRoomBooking.Services.Users;

internal sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<User> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await _userRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"User {id} was not found.");
}
