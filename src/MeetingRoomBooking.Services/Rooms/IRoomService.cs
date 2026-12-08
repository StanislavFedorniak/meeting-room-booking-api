using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Services.Rooms;

public interface IRoomService
{
    Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken cancellationToken);
}
