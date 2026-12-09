using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Repositories;
using Microsoft.Extensions.Options;

namespace MeetingRoomBooking.Services.Bookings;

internal sealed class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly TimeProvider _timeProvider;
    private readonly BookingOptions _options;

    public BookingService(
        IBookingRepository bookingRepository,
        IRoomRepository roomRepository,
        TimeProvider timeProvider,
        IOptions<BookingOptions> options)
    {
        _bookingRepository = bookingRepository;
        _roomRepository = roomRepository;
        _timeProvider = timeProvider;
        _options = options.Value;
    }

    public async Task<Booking> GetByIdAsync(int id, Actor actor, CancellationToken cancellationToken)
    {
        var booking = await _bookingRepository.GetByIdAsync(id, cancellationToken);

        return booking is not null && actor.CanManage(booking) ? booking : throw BookingNotFound(id);
    }

    public Task<IReadOnlyList<Booking>> GetMineAsync(Actor actor, CancellationToken cancellationToken) =>
        _bookingRepository.GetByOwnerAsync(actor.UserId, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

    public async Task<Booking> CreateAsync(CreateBookingInput input, Actor actor, CancellationToken cancellationToken)
    {
        if (input.EndUtc <= input.StartUtc)
        {
            throw new DomainValidationException("end", "End must be after start.");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        EnsureWithinTimeLimits(input.StartUtc, input.EndUtc, nowUtc);

        await EnsureRoomExistsAsync(input.RoomId, cancellationToken);

        if (await _bookingRepository.HasActiveOverlapAsync(
                input.RoomId, input.StartUtc, input.EndUtc, cancellationToken))
        {
            throw ConflictException.BookingOverlap();
        }

        var booking = new Booking(
            input.RoomId,
            actor.UserId,
            input.Title.Trim(),
            input.StartUtc,
            input.EndUtc,
            nowUtc);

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

    public async Task<Booking> CancelAsync(int id, Actor actor, CancellationToken cancellationToken)
    {
        var booking = await _bookingRepository.GetForUpdateAsync(id, cancellationToken)
            ?? throw BookingNotFound(id);

        if (!actor.CanManage(booking))
        {
            throw ForbiddenException.NotBookingOwner();
        }

        booking.Cancel(_timeProvider.GetUtcNow().UtcDateTime);

        await _bookingRepository.UpdateAsync(booking, cancellationToken);

        return booking;
    }

    private static NotFoundException BookingNotFound(int id) => new($"Booking {id} was not found.");

    private void EnsureWithinTimeLimits(DateTime startUtc, DateTime endUtc, DateTime nowUtc)
    {
        if (startUtc < nowUtc)
        {
            throw new DomainValidationException("start", "Start must not be in the past.");
        }

        if (startUtc > nowUtc + _options.BookingHorizon)
        {
            throw new DomainValidationException(
                "start", $"Start must be within {_options.BookingHorizon.TotalDays:0.##} days from now.");
        }

        var duration = endUtc - startUtc;
        if (duration < _options.MinDuration || duration > _options.MaxDuration)
        {
            throw new DomainValidationException(
                "end",
                $"Duration must be between {_options.MinDuration.TotalMinutes:0.##} minutes " +
                $"and {_options.MaxDuration.TotalHours:0.##} hours.");
        }
    }

    private async Task EnsureRoomExistsAsync(int roomId, CancellationToken cancellationToken)
    {
        if (!await _roomRepository.ExistsAsync(roomId, cancellationToken))
        {
            throw new NotFoundException($"Room {roomId} was not found.");
        }
    }
}
