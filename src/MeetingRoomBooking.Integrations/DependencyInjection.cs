using MeetingRoomBooking.Core.Ports;
using MeetingRoomBooking.Integrations.Security;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingRoomBooking.Integrations;

public static class DependencyInjection
{
    public static IServiceCollection AddIntegrations(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();

        return services;
    }
}
