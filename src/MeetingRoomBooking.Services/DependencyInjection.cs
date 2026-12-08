using MeetingRoomBooking.Services.Rooms;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingRoomBooking.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IRoomService, RoomService>();

        return services;
    }
}
