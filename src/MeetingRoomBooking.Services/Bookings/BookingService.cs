using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Repositories;

namespace MeetingRoomBooking.Services.Bookings;

internal sealed class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly TimeProvider _timeProvider;

    public BookingService(IBookingRepository bookingRepository, IRoomRepository roomRepository, TimeProvider timeProvider)
    {
        _bookingRepository = bookingRepository;
        _roomRepository = roomRepository;
        _timeProvider = timeProvider;
    }

    public async Task<Booking> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await _bookingRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Booking {id} was not found.");

    public async Task<Booking> CreateAsync(CreateBookingInput input, CancellationToken cancellationToken)
    {
        if (input.EndUtc <= input.StartUtc)
        {
            throw new DomainValidationException("end", "End must be after start.");
        }

        await EnsureRoomExistsAsync(input.RoomId, cancellationToken);

        if (await _bookingRepository.HasActiveOverlapAsync(
                input.RoomId, input.StartUtc, input.EndUtc, cancellationToken))
        {
            throw ConflictException.BookingOverlap();
        }

        var booking = new Booking(
            input.RoomId,
            input.Title.Trim(),
            input.StartUtc,
            input.EndUtc,
            _timeProvider.GetUtcNow().UtcDateTime);

        await _bookingRepository.AddAsync(booking, cancellationToken);

        return booking;
    }

    public async Task<IReadOnlyList<Booking>> GetRoomScheduleAsync(
        int roomId, DateOnly date, CancellationToken cancellationToken)
    {
        if (date == DateOnly.MaxValue)
        {
            throw new DomainValidationException("date", "The date is out of the supported range.");
        }

        await EnsureRoomExistsAsync(roomId, cancellationToken);

        var dayStartUtc = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEndUtc = dayStartUtc.AddDays(1);

        return await _bookingRepository.GetActiveOverlappingAsync(roomId, dayStartUtc, dayEndUtc, cancellationToken);
    }

    public async Task<Booking> CancelAsync(int id, CancellationToken cancellationToken)
    {
        var booking = await GetByIdAsync(id, cancellationToken);

        booking.Cancel(_timeProvider.GetUtcNow().UtcDateTime);

        await _bookingRepository.UpdateAsync(booking, cancellationToken);

        return booking;
    }

    private async Task EnsureRoomExistsAsync(int roomId, CancellationToken cancellationToken)
    {
        if (!await _roomRepository.ExistsAsync(roomId, cancellationToken))
        {
            throw new NotFoundException($"Room {roomId} was not found.");
        }
    }
}
