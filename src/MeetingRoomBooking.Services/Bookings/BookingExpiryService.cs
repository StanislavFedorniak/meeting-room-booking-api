using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Repositories;

namespace MeetingRoomBooking.Services.Bookings;

internal sealed class BookingExpiryService : IBookingExpiryService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly TimeProvider _timeProvider;

    public BookingExpiryService(IBookingRepository bookingRepository, TimeProvider timeProvider)
    {
        _bookingRepository = bookingRepository;
        _timeProvider = timeProvider;
    }

    public async Task<int> ExpireOverdueAsync(int? roomId, CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var overdue = await _bookingRepository.GetOverduePendingForUpdateAsync(nowUtc, roomId, cancellationToken);

        var expired = 0;
        foreach (var booking in overdue)
        {
            booking.Expire(nowUtc);

            try
            {
                await _bookingRepository.UpdateAsync(booking, cancellationToken);
                expired++;
            }
            catch (ConflictException)
            {
                continue;
            }
        }

        return expired;
    }
}
