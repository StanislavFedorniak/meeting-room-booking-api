using MeetingRoomBooking.Core.Ports;
using MeetingRoomBooking.Integrations.ExchangeRates;
using MeetingRoomBooking.Integrations.Payments;
using MeetingRoomBooking.Integrations.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MeetingRoomBooking.Integrations;

public static class DependencyInjection
{
    public static IServiceCollection AddIntegrations(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();

        var exchangeRatesSection = configuration.GetSection(ExchangeRateOptions.SectionName);
        services.AddOptions<ExchangeRateOptions>()
            .Bind(exchangeRatesSection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<IExchangeRateProvider, FrankfurterExchangeRateProvider>((provider, client) =>
                client.BaseAddress = new Uri(provider.GetRequiredService<IOptions<ExchangeRateOptions>>().Value.BaseUrl))
            .AddStandardResilienceHandler(resilience =>
            {
                var attemptTimeout = (exchangeRatesSection.Get<ExchangeRateOptions>() ?? new ExchangeRateOptions()).Timeout;
                resilience.AttemptTimeout.Timeout = attemptTimeout;
                resilience.TotalRequestTimeout.Timeout = attemptTimeout * 3;
                resilience.CircuitBreaker.SamplingDuration = attemptTimeout * 2;
            });

        services.AddOptions<MockPaymentOptions>()
            .Bind(configuration.GetSection(MockPaymentOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<MockPaymentProvider>();
        services.AddKeyedSingleton<IPaymentProvider>(
            MockPaymentProvider.ProviderName, (provider, _) => provider.GetRequiredService<MockPaymentProvider>());
        services.AddKeyedSingleton<IPaymentSimulator>(
            MockPaymentProvider.ProviderName, (provider, _) => provider.GetRequiredService<MockPaymentProvider>());

        return services;
    }
}
