using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Core.Repositories;

public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Whether an active booking of the room overlaps the half-open range [startUtc, endUtc).
    /// </summary>
    Task<bool> HasActiveOverlapAsync(int roomId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Persists a new booking.
    /// </summary>
    /// <exception cref="Exceptions.ConflictException">An overlapping active booking was saved concurrently.</exception>
    Task AddAsync(Booking booking, CancellationToken cancellationToken);
}
