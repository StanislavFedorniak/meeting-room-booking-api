using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Core.Repositories;

public interface IPaymentRepository
{
    /// <summary>The most recent payment of the booking, or <c>null</c> for a booking without one.</summary>
    Task<Payment?> GetLatestForBookingAsync(int bookingId, CancellationToken cancellationToken);

    /// <summary>A payment with its booking, read-only.</summary>
    Task<Payment?> GetByReferenceAsync(string provider, string providerReference, CancellationToken cancellationToken);

    /// <summary>
    /// Loads a payment with its booking to be changed and saved with <see cref="UpdateAsync"/>.
    /// </summary>
    Task<Payment?> GetByReferenceForUpdateAsync(
        string provider, string providerReference, CancellationToken cancellationToken);

    Task AddAsync(Payment payment, CancellationToken cancellationToken);

    /// <summary>
    /// Persists changes of a payment loaded with <see cref="GetByReferenceForUpdateAsync"/> and of its booking
    /// in one transaction.
    /// </summary>
    /// <exception cref="Exceptions.ConflictException">
    /// The payment or its booking was changed by another request since it was loaded; pending changes are discarded.
    /// </exception>
    Task UpdateAsync(Payment payment, CancellationToken cancellationToken);
}
