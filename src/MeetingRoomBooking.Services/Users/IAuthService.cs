using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Services.Users;

public interface IAuthService
{
    /// <exception cref="Core.Exceptions.AuthenticationFailedException">The email is unknown or the password is wrong.</exception>
    Task<User> ValidateCredentialsAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>
    /// Registers a user with the <see cref="Core.Enums.UserRole.User"/> role.
    /// </summary>
    /// <exception cref="Core.Exceptions.ConflictException">The email is already registered.</exception>
    Task<User> RegisterAsync(RegisterUserInput input, CancellationToken cancellationToken);
}
