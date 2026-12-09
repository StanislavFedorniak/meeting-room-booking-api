using MeetingRoomBooking.Core.Ports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MeetingRoomBooking.Services.Payments;

/// <summary>
/// Finds payment providers registered as keyed services by their name.
/// </summary>
internal sealed class PaymentProviderResolver
{
    private readonly IServiceProvider _services;
    private readonly PaymentOptions _options;

    public PaymentProviderResolver(IServiceProvider services, IOptions<PaymentOptions> options)
    {
        _services = services;
        _options = options.Value;
    }

    /// <summary>The provider selected by <c>Payments:Provider</c>.</summary>
    public IPaymentProvider GetActive() =>
        Find(_options.Provider)
        ?? throw new InvalidOperationException(
            $"Payment provider '{_options.Provider}' set in {PaymentOptions.SectionName}:Provider is not registered.");

    public IPaymentProvider? Find(string name) => _services.GetKeyedService<IPaymentProvider>(name);

    public IPaymentSimulator? FindSimulator(string name) => _services.GetKeyedService<IPaymentSimulator>(name);
}
