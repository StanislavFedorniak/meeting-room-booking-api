using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomBooking.Data.Repositories;

internal sealed class PaymentRepository : IPaymentRepository
{
    private readonly BookingDbContext _dbContext;

    public PaymentRepository(BookingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Payment?> GetLatestForBookingAsync(int bookingId, CancellationToken cancellationToken) =>
        _dbContext.Payments
            .AsNoTracking()
            .Where(payment => payment.BookingId == bookingId)
            .OrderByDescending(payment => payment.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Payment?> GetByReferenceAsync(
        string provider, string providerReference, CancellationToken cancellationToken) =>
        ByReference(provider, providerReference)
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Payment?> GetByReferenceForUpdateAsync(
        string provider, string providerReference, CancellationToken cancellationToken) =>
        ByReference(provider, providerReference).FirstOrDefaultAsync(cancellationToken);

    public async Task AddAsync(Payment payment, CancellationToken cancellationToken)
    {
        _dbContext.Payments.Add(payment);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Payment payment, CancellationToken cancellationToken)
    {
        if (_dbContext.Entry(payment).State == EntityState.Detached)
        {
            throw new InvalidOperationException(
                $"Payment {payment.Id} must be loaded with {nameof(GetByReferenceForUpdateAsync)} before it is updated.");
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _dbContext.ChangeTracker.Clear();
            throw ConflictException.PaymentModifiedConcurrently();
        }
    }

    private IQueryable<Payment> ByReference(string provider, string providerReference) =>
        _dbContext.Payments
            .Include(payment => payment.Booking)
            .Where(payment => payment.Provider == provider && payment.ProviderReference == providerReference);
}
