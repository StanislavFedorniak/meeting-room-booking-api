using MeetingRoomBooking.Services.Bookings;
using MeetingRoomBooking.Services.Payments;
using MeetingRoomBooking.Services.Pricing;
using MeetingRoomBooking.Services.Rooms;
using MeetingRoomBooking.Services.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingRoomBooking.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BookingOptions>()
            .Bind(configuration.GetSection(BookingOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.MinDuration < options.MaxDuration,
                $"{BookingOptions.SectionName}:MinDuration must be less than MaxDuration.")
            .ValidateOnStart();

        services.AddOptions<PaymentOptions>()
            .Bind(configuration.GetSection(PaymentOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IBookingExpiryService, BookingExpiryService>();
        services.AddScoped<ICurrencyConverter, CurrencyConverter>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<PaymentProviderResolver>();

        return services;
    }
}
