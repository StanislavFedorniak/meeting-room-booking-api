using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Services.Bookings;

public interface IBookingService
{
    /// <exception cref="Core.Exceptions.NotFoundException">
    /// The booking does not exist or belongs to another user and the actor is not an administrator.
    /// </exception>
    Task<BookingDetails> GetByIdAsync(int id, Actor actor, CancellationToken cancellationToken);

    /// <summary>
    /// The actor's own bookings in any status, upcoming first.
    /// </summary>
    Task<IReadOnlyList<Booking>> GetMineAsync(Actor actor, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a booking owned by the actor: confirmed for a free room, pending payment for a paid one, whose
    /// payment is started with the active provider. Overdue pending bookings of the room are expired first, so they
    /// never block the slot.
    /// </summary>
    /// <exception cref="Core.Exceptions.DomainValidationException">The end is not after the start.</exception>
    /// <exception cref="Core.Exceptions.NotFoundException">The room does not exist.</exception>
    /// <exception cref="Core.Exceptions.ConflictException">A slot-holding booking of the room overlaps the range.</exception>
    /// <exception cref="Core.Exceptions.ExternalServiceException">
    /// The exchange-rate or payment provider is unavailable.
    /// </exception>
    Task<BookingDetails> CreateAsync(CreateBookingInput input, Actor actor, CancellationToken cancellationToken);

    /// <summary>
    /// Confirmed and pending-payment bookings of the room that overlap the UTC day <paramref name="date"/>,
    /// ordered by start.
    /// </summary>
    /// <exception cref="Core.Exceptions.DomainValidationException">The day after the date is out of range.</exception>
    /// <exception cref="Core.Exceptions.NotFoundException">The room does not exist.</exception>
    Task<IReadOnlyList<Booking>> GetRoomScheduleAsync(int roomId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>
    /// Marks the booking as cancelled and frees its time slot; the record is kept.
    /// </summary>
    /// <exception cref="Core.Exceptions.NotFoundException">The booking does not exist.</exception>
    /// <exception cref="Core.Exceptions.ForbiddenException">
    /// The booking belongs to another user and the actor is not an administrator.
    /// </exception>
    /// <exception cref="Core.Exceptions.ConflictException">
    /// The booking is already cancelled, no longer holds its slot, or has already started.
    /// </exception>
    Task<Booking> CancelAsync(int id, Actor actor, CancellationToken cancellationToken);
}
