using System.Globalization;
using MeetingRoomBooking.Core;
using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Repositories;
using MeetingRoomBooking.Services.Payments;
using MeetingRoomBooking.Services.Pricing;
using Microsoft.Extensions.Options;

namespace MeetingRoomBooking.Services.Bookings;

internal sealed class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IBookingExpiryService _expiryService;
    private readonly ICurrencyConverter _currencyConverter;
    private readonly IPaymentService _paymentService;
    private readonly TimeProvider _timeProvider;
    private readonly BookingOptions _options;
    private readonly PaymentOptions _paymentOptions;

    public BookingService(
        IBookingRepository bookingRepository,
        IRoomRepository roomRepository,
        IPaymentRepository paymentRepository,
        IBookingExpiryService expiryService,
        ICurrencyConverter currencyConverter,
        IPaymentService paymentService,
        TimeProvider timeProvider,
        IOptions<BookingOptions> options,
        IOptions<PaymentOptions> paymentOptions)
    {
        _bookingRepository = bookingRepository;
        _roomRepository = roomRepository;
        _paymentRepository = paymentRepository;
        _expiryService = expiryService;
        _currencyConverter = currencyConverter;
        _paymentService = paymentService;
        _timeProvider = timeProvider;
        _options = options.Value;
        _paymentOptions = paymentOptions.Value;
    }

    public async Task<BookingDetails> GetByIdAsync(int id, Actor actor, CancellationToken cancellationToken)
    {
        var booking = await _bookingRepository.GetByIdAsync(id, cancellationToken);
        if (booking is null || !actor.CanManage(booking))
        {
            throw BookingNotFound(id);
        }

        var payment = await _paymentRepository.GetLatestForBookingAsync(id, cancellationToken);

        return new BookingDetails(booking, payment);
    }

    public Task<IReadOnlyList<Booking>> GetMineAsync(Actor actor, CancellationToken cancellationToken) =>
        _bookingRepository.GetByOwnerAsync(actor.UserId, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

    public async Task<BookingDetails> CreateAsync(
        CreateBookingInput input, Actor actor, CancellationToken cancellationToken)
    {
        if (input.EndUtc <= input.StartUtc)
        {
            throw new DomainValidationException("end", "End must be after start.");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        EnsureWithinTimeLimits(input.StartUtc, input.EndUtc, nowUtc);

        var room = await _roomRepository.GetByIdAsync(input.RoomId, cancellationToken)
            ?? throw RoomNotFound(input.RoomId);

        await _expiryService.ExpireOverdueAsync(room.Id, cancellationToken);

        if (await _bookingRepository.HasSlotOverlapAsync(
                room.Id, input.StartUtc, input.EndUtc, cancellationToken))
        {
            throw ConflictException.BookingOverlap();
        }

        var charge = await GetChargeAsync(room, input, cancellationToken);

        var booking = new Booking(
            room.Id,
            actor.UserId,
            input.Title.Trim(),
            input.StartUtc,
            input.EndUtc,
            nowUtc,
            charge,
            charge is null ? null : nowUtc + _paymentOptions.PendingTimeout);

        await _bookingRepository.AddAsync(booking, cancellationToken);

        var payment = charge is null ? null : await _paymentService.StartAsync(booking, cancellationToken);

        return new BookingDetails(booking, payment);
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

        return await _bookingRepository.GetSlotHoldingOverlappingAsync(
            roomId, dayStartUtc, dayEndUtc, cancellationToken);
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

    private static NotFoundException RoomNotFound(int id) => new($"Room {id} was not found.");

    /// <summary>
    /// For a paid room, converts the entered amount to EUR and checks that it covers the price of the booking.
    /// </summary>
    private async Task<BookingCharge?> GetChargeAsync(
        Room room, CreateBookingInput input, CancellationToken cancellationToken)
    {
        if (room.PricePerHourEur is not { } pricePerHourEur)
        {
            if (input.Amount is not null || input.Currency is not null)
            {
                throw new DomainValidationException("amount", "A free room needs no amount or currency.");
            }

            return null;
        }

        if (input.Amount is not { } amount || input.Currency is not { } currency)
        {
            throw new DomainValidationException("amount", "A paid room needs an amount and a currency.");
        }

        var hours = (decimal)(input.EndUtc - input.StartUtc).Ticks / TimeSpan.TicksPerHour;
        var priceEur = Money.Round(pricePerHourEur * hours);

        var converted = await _currencyConverter.ConvertToEurAsync(amount, currency, cancellationToken);
        if (converted.AmountEur < priceEur)
        {
            throw new DomainValidationException(
                "amount",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The amount is {converted.AmountEur:0.00} EUR but the booking costs {priceEur:0.00} EUR."));
        }

        return new BookingCharge(priceEur, amount, currency, converted.AmountEur, converted.Rate, converted.RateDate);
    }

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
            throw RoomNotFound(roomId);
        }
    }
}
