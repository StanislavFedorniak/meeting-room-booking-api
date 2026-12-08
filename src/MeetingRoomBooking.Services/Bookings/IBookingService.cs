using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Services.Bookings;

public interface IBookingService
{
    /// <exception cref="Core.Exceptions.NotFoundException">The booking does not exist.</exception>
    Task<Booking> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <exception cref="Core.Exceptions.DomainValidationException">The end is not after the start.</exception>
    /// <exception cref="Core.Exceptions.NotFoundException">The room does not exist.</exception>
    /// <exception cref="Core.Exceptions.ConflictException">An active booking of the room overlaps the range.</exception>
    Task<Booking> CreateAsync(CreateBookingInput input, CancellationToken cancellationToken);

    /// <summary>
    /// Active bookings of the room that overlap the UTC day <paramref name="date"/>, ordered by start.
    /// </summary>
    /// <exception cref="Core.Exceptions.DomainValidationException">The day after the date is out of range.</exception>
    /// <exception cref="Core.Exceptions.NotFoundException">The room does not exist.</exception>
    Task<IReadOnlyList<Booking>> GetRoomScheduleAsync(int roomId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>
    /// Marks the booking as cancelled and frees its time slot; the record is kept.
    /// </summary>
    /// <exception cref="Core.Exceptions.NotFoundException">The booking does not exist.</exception>
    /// <exception cref="Core.Exceptions.ConflictException">The booking is already cancelled.</exception>
    Task<Booking> CancelAsync(int id, CancellationToken cancellationToken);
}
