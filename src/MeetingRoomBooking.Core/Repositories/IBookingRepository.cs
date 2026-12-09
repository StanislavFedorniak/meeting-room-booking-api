using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Core.Repositories;

public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Loads a booking that is going to be changed and saved with <see cref="UpdateAsync"/>.
    /// </summary>
    Task<Booking?> GetForUpdateAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Whether an active booking of the room overlaps the half-open range [startUtc, endUtc).
    /// </summary>
    Task<bool> HasActiveOverlapAsync(int roomId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Active bookings of the room that overlap the half-open range [fromUtc, toUtc), ordered by start.
    /// </summary>
    Task<IReadOnlyList<Booking>> GetActiveOverlappingAsync(
        int roomId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    /// <summary>
    /// All bookings of the owner in any status: those not yet ended at <paramref name="nowUtc"/> first, earliest start
    /// first, then past ones, latest start first.
    /// </summary>
    Task<IReadOnlyList<Booking>> GetByOwnerAsync(int ownerId, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Persists a new booking.
    /// </summary>
    /// <exception cref="Exceptions.ConflictException">An overlapping active booking was saved concurrently.</exception>
    Task AddAsync(Booking booking, CancellationToken cancellationToken);

    /// <summary>
    /// Persists changes of a booking loaded with <see cref="GetForUpdateAsync"/>.
    /// </summary>
    /// <exception cref="Exceptions.ConflictException">The booking was changed by another request since it was loaded.</exception>
    Task UpdateAsync(Booking booking, CancellationToken cancellationToken);
}
