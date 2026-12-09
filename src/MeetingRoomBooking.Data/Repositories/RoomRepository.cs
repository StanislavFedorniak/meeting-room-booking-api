using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomBooking.Data.Repositories;

internal sealed class RoomRepository : IRoomRepository
{
    private readonly BookingDbContext _dbContext;

    public RoomRepository(BookingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken cancellationToken) =>
        await _dbContext.Rooms
            .AsNoTracking()
            .OrderBy(room => room.Name)
            .ToListAsync(cancellationToken);

    public Task<Room?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        _dbContext.Rooms
            .AsNoTracking()
            .FirstOrDefaultAsync(room => room.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        _dbContext.Rooms.AnyAsync(room => room.Id == id, cancellationToken);
}
