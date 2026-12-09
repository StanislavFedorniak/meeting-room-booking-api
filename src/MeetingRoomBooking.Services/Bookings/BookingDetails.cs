using MeetingRoomBooking.Core.Entities;

namespace MeetingRoomBooking.Services.Bookings;

/// <summary>
/// A booking with its latest payment; <see cref="Payment"/> is <c>null</c> for a free booking.
/// </summary>
public sealed record BookingDetails
{
    public BookingDetails(Booking booking, Payment? payment)
    {
        Booking = booking;
        Payment = payment;
    }

    public Booking Booking { get; }

    public Payment? Payment { get; }
}
