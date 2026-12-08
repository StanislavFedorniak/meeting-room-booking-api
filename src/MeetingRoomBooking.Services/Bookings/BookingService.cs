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

        if (!await _roomRepository.ExistsAsync(input.RoomId, cancellationToken))
        {
            throw new NotFoundException($"Room {input.RoomId} was not found.");
        }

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
}
