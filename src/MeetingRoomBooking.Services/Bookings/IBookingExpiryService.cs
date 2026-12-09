namespace MeetingRoomBooking.Services.Bookings;

public interface IBookingExpiryService
{
    /// <summary>
    /// Moves bookings whose payment is overdue from <c>PendingPayment</c> to <c>Expired</c>, freeing their slots.
    /// A booking changed concurrently by another request is skipped.
    /// </summary>
    /// <param name="roomId">Only bookings of this room, or all rooms when <c>null</c>.</param>
    /// <param name="cancellationToken">Cancellation of the operation.</param>
    /// <returns>The number of bookings expired.</returns>
    Task<int> ExpireOverdueAsync(int? roomId, CancellationToken cancellationToken);
}
