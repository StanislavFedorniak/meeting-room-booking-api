using MeetingRoomBooking.Services.Bookings;
using MeetingRoomBooking.Services.Rooms;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingRoomBooking.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IBookingService, BookingService>();

        return services;
    }
}
