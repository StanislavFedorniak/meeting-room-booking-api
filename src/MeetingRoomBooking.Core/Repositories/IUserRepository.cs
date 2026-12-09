using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Core.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <param name="normalizedEmail">Email normalized with <see cref="User.NormalizeEmail"/>.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    /// <param name="normalizedEmail">Email normalized with <see cref="User.NormalizeEmail"/>.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    /// <summary>
    /// Persists a new user.
    /// </summary>
    /// <exception cref="Exceptions.ConflictException">A user with the same email was saved concurrently.</exception>
    Task AddAsync(User user, CancellationToken cancellationToken);
}
