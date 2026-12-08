using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Repositories;

namespace MeetingRoomBooking.Services.Rooms;

internal sealed class RoomService : IRoomService
{
    private readonly IRoomRepository _roomRepository;

    public RoomService(IRoomRepository roomRepository)
    {
        _roomRepository = roomRepository;
    }

    public Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken cancellationToken) =>
        _roomRepository.GetAllAsync(cancellationToken);
}
