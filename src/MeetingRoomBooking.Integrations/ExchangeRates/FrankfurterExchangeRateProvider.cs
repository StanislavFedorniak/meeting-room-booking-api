using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MeetingRoomBooking.Core;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Ports;
using Microsoft.Extensions.Logging;
using Polly;

namespace MeetingRoomBooking.Integrations.ExchangeRates;

/// <summary>
/// Reads the latest rate from the Frankfurter API v2 (<c>GET v2/rate/{base}/EUR</c>).
/// </summary>
internal sealed class FrankfurterExchangeRateProvider : IExchangeRateProvider
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FrankfurterExchangeRateProvider> _logger;

    public FrankfurterExchangeRateProvider(HttpClient httpClient, ILogger<FrankfurterExchangeRateProvider> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<ExchangeRate?> GetRateToEurAsync(string currency, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.GetAsync(
                $"v2/rate/{Uri.EscapeDataString(currency)}/{Money.Eur}", cancellationToken);

            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Frankfurter returned {StatusCode} for currency {Currency}.", (int)response.StatusCode, currency);
                throw ExternalServiceException.ExchangeRatesUnavailable();
            }

            var body = await response.Content.ReadFromJsonAsync<FrankfurterRateResponse>(cancellationToken);
            if (body is not { Rate: > 0, Date: { } date } || body.Base != currency || body.Quote != Money.Eur)
            {
                _logger.LogWarning("Frankfurter returned an unexpected rate for currency {Currency}.", currency);
                throw ExternalServiceException.ExchangeRatesUnavailable();
            }

            return new ExchangeRate(currency, body.Rate, date);
        }
        catch (Exception exception) when (IsTransportFailure(exception, cancellationToken))
        {
            _logger.LogWarning(exception, "Frankfurter request for currency {Currency} failed.", currency);
            throw ExternalServiceException.ExchangeRatesUnavailable(exception);
        }
    }

    private static bool IsTransportFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or JsonException or ExecutionRejectedException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    private sealed class FrankfurterRateResponse
    {
        public DateOnly? Date { get; set; }

        public string? Base { get; set; }

        public string? Quote { get; set; }

        public decimal Rate { get; set; }
    }
}
