using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Core.Repositories;

public interface IRoomRepository
{
    Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken cancellationToken);
}
