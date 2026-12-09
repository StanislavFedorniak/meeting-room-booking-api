using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MeetingRoomBooking.Data.Repositories;

internal sealed class BookingRepository : IBookingRepository
{
    private readonly BookingDbContext _dbContext;

    public BookingRepository(BookingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Booking?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        _dbContext.Bookings
            .AsNoTracking()
            .FirstOrDefaultAsync(booking => booking.Id == id, cancellationToken);

    public Task<Booking?> GetForUpdateAsync(int id, CancellationToken cancellationToken) =>
        _dbContext.Bookings.FirstOrDefaultAsync(booking => booking.Id == id, cancellationToken);

    public Task<bool> HasActiveOverlapAsync(
        int roomId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken) =>
        _dbContext.Bookings.AnyAsync(
            booking => booking.RoomId == roomId
                && booking.Status == BookingStatus.Active
                && booking.StartUtc < endUtc
                && startUtc < booking.EndUtc,
            cancellationToken);

    public async Task<IReadOnlyList<Booking>> GetActiveOverlappingAsync(
        int roomId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
        await _dbContext.Bookings
            .AsNoTracking()
            .Where(booking => booking.RoomId == roomId
                && booking.Status == BookingStatus.Active
                && booking.StartUtc < toUtc
                && fromUtc < booking.EndUtc)
            .OrderBy(booking => booking.StartUtc)
            .ThenBy(booking => booking.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Booking>> GetByOwnerAsync(
        int ownerId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var bookings = await _dbContext.Bookings
            .AsNoTracking()
            .Where(booking => booking.OwnerId == ownerId)
            .ToListAsync(cancellationToken);

        var upcoming = bookings.Where(booking => booking.EndUtc > nowUtc).OrderBy(booking => booking.StartUtc);
        var past = bookings.Where(booking => booking.EndUtc <= nowUtc).OrderByDescending(booking => booking.StartUtc);

        return upcoming.Concat(past).ToList();
    }

    public async Task AddAsync(Booking booking, CancellationToken cancellationToken)
    {
        _dbContext.Bookings.Add(booking);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ExclusionViolation })
        {
            _dbContext.Entry(booking).State = EntityState.Detached;
            throw ConflictException.BookingOverlap();
        }
    }

    public async Task UpdateAsync(Booking booking, CancellationToken cancellationToken)
    {
        if (_dbContext.Entry(booking).State == EntityState.Detached)
        {
            throw new InvalidOperationException(
                $"Booking {booking.Id} must be loaded with {nameof(GetForUpdateAsync)} before it is updated.");
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw ConflictException.BookingModifiedConcurrently();
        }
    }
}
