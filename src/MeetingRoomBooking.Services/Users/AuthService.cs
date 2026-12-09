using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Ports;
using MeetingRoomBooking.Core.Repositories;

namespace MeetingRoomBooking.Services.Users;

internal sealed class AuthService : IAuthService
{
    private static string? s_dummyPasswordHash;

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly TimeProvider _timeProvider;

    public AuthService(IUserRepository userRepository, IPasswordHasher passwordHasher, TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _timeProvider = timeProvider;
    }

    public async Task<User> ValidateCredentialsAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByEmailAsync(User.NormalizeEmail(email), cancellationToken);

        if (user is null)
        {
            SpendVerificationTimeForUnknownUser(password);

            throw new AuthenticationFailedException();
        }

        if (!_passwordHasher.Verify(user.PasswordHash, password))
        {
            throw new AuthenticationFailedException();
        }

        return user;
    }

    public async Task<User> RegisterAsync(RegisterUserInput input, CancellationToken cancellationToken)
    {
        if (await _userRepository.ExistsByEmailAsync(User.NormalizeEmail(input.Email), cancellationToken))
        {
            throw ConflictException.EmailAlreadyRegistered();
        }

        var user = new User(
            input.Email,
            _passwordHasher.Hash(input.Password),
            input.DisplayName.Trim(),
            UserRole.User,
            _timeProvider.GetUtcNow().UtcDateTime);

        await _userRepository.AddAsync(user, cancellationToken);

        return user;
    }

    /// <summary>
    /// Verifies the password against a dummy hash so that an unknown email takes as long as a wrong password.
    /// </summary>
    private void SpendVerificationTimeForUnknownUser(string password) =>
        _passwordHasher.Verify(GetDummyPasswordHash(_passwordHasher), password);

    private static string GetDummyPasswordHash(IPasswordHasher passwordHasher) =>
        s_dummyPasswordHash ??= passwordHasher.Hash(Guid.NewGuid().ToString());
}
