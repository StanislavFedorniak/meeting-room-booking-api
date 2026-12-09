using MeetingRoomBooking.Services.Bookings;
using Microsoft.Extensions.Options;

namespace MeetingRoomBooking.Api.Bookings;

/// <summary>
/// Periodically expires bookings whose payment is overdue, so they free their slots.
/// </summary>
internal sealed partial class BookingExpiryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _interval;
    private readonly ILogger<BookingExpiryWorker> _logger;

    public BookingExpiryWorker(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        IOptions<BookingOptions> options,
        ILogger<BookingExpiryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _interval = options.Value.ExpirySweepInterval;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval, _timeProvider);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await SweepAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
    }

    private async Task SweepAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var expiryService = scope.ServiceProvider.GetRequiredService<IBookingExpiryService>();
            var expired = await expiryService.ExpireOverdueAsync(null, stoppingToken);

            if (expired > 0)
            {
                LogExpired(expired);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogSweepFailed(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Expired {Count} booking(s) with overdue payment.")]
    private partial void LogExpired(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Expiring bookings with overdue payment failed.")]
    private partial void LogSweepFailed(Exception exception);
}
