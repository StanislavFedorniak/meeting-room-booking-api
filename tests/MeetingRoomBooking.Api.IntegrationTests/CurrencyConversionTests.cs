using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using MeetingRoomBooking.Api.Bookings;
using MeetingRoomBooking.Core;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomBooking.Api.IntegrationTests;

public sealed class CurrencyConversionTests : IAsyncLifetime
{
    private const int FreeRoomId = 1;
    private const int PaidRoomId = 4;
    private const string ProblemJson = "application/problem+json";
    private const string Start = "2026-12-10T10:00:00Z";
    private const string End = "2026-12-10T11:00:00Z";

    private readonly PostgresApiFactory _factory;

    public CurrencyConversionTests(PostgresApiFactory factory)
    {
        _factory = factory;
    }

    public async ValueTask InitializeAsync()
    {
        await _factory.ResetAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory]
    [InlineData("USD", "30", "0.85", "25.50")]
    [InlineData("UAH", "1250", "0.020424", "25.53")]
    public async Task CreateBooking_ForeignCurrency_StoresOriginalAmountRateAndEurAmount(
        string currency, string amountText, string rateText, string expectedEurText)
    {
        var amount = decimal.Parse(amountText, CultureInfo.InvariantCulture);
        var rate = decimal.Parse(rateText, CultureInfo.InvariantCulture);
        _factory.ExchangeRates.SetRate(currency, rate);
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        var ct = TestContext.Current.CancellationToken;

        using var response = await PostBookingAsync(client, PaidRoomId, amount, currency);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<BookingResponse>(ct);

        var stored = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{created!.Id}", ct);
        var charge = stored?.Charge;
        Assert.NotNull(charge);
        Assert.Equal(25.00m, charge.PriceEur);
        Assert.Equal(amount, charge.Amount);
        Assert.Equal(currency, charge.Currency);
        Assert.Equal(rate, charge.ExchangeRate);
        Assert.Equal(FakeExchangeRateProvider.RateDate, charge.ExchangeRateDate);
        Assert.Equal(decimal.Parse(expectedEurText, CultureInfo.InvariantCulture), charge.AmountEur);
        Assert.Equal(Money.Round(charge.Amount * charge.ExchangeRate), charge.AmountEur);
    }

    [Fact]
    public async Task CreateBooking_Eur_UsesRateOneWithoutCallingProvider()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        var charge = (await CreateBookingAsync(client, 25m, "EUR")).Charge;

        Assert.NotNull(charge);
        Assert.Equal(1m, charge.ExchangeRate);
        Assert.Equal(25.00m, charge.AmountEur);
        Assert.Equal(DateOnly.FromDateTime(PostgresApiFactory.DefaultUtcNow.UtcDateTime), charge.ExchangeRateDate);
        Assert.Equal(0, _factory.ExchangeRates.Calls);
    }

    [Fact]
    public async Task CreateBooking_AmountBelowPrice_Returns400()
    {
        _factory.ExchangeRates.SetRate("USD", 0.85m);
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        using var response = await PostBookingAsync(client, PaidRoomId, 29m, "USD");

        await AssertValidationProblemAsync(response, "amount");
    }

    [Fact]
    public async Task CreateBooking_CurrencyUnknownToProvider_Returns400()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        using var response = await PostBookingAsync(client, PaidRoomId, 100m, "XYZ");

        await AssertValidationProblemAsync(response, "currency");
    }

    [Theory]
    [InlineData("usd")]
    [InlineData("EURO")]
    [InlineData("U1D")]
    public async Task CreateBooking_MalformedCurrency_Returns400WithoutCallingProvider(string currency)
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        using var response = await PostBookingAsync(client, PaidRoomId, 100m, currency);

        await AssertValidationProblemAsync(response, "currency");
        Assert.Equal(0, _factory.ExchangeRates.Calls);
    }

    [Fact]
    public async Task CreateBooking_AmountWithMoreThanTwoDecimals_Returns400()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        using var response = await PostBookingAsync(client, PaidRoomId, 25.001m, "EUR");

        await AssertValidationProblemAsync(response, "amount");
    }

    [Fact]
    public async Task CreateBooking_PaidRoomWithoutAmount_OrFreeRoomWithAmount_Returns400()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        using var paidWithoutAmount = await PostBookingAsync(client, PaidRoomId, null, null);
        using var freeWithAmount = await PostBookingAsync(client, FreeRoomId, 25m, "EUR");

        await AssertValidationProblemAsync(paidWithoutAmount, "amount");
        await AssertValidationProblemAsync(freeWithAmount, "amount");
    }

    [Fact]
    public async Task CreateBooking_ProviderUnavailable_Returns503AndCreatesNoBooking()
    {
        _factory.ExchangeRates.IsUnavailable = true;
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        var ct = TestContext.Current.CancellationToken;

        using var response = await PostBookingAsync(client, PaidRoomId, 30m, "USD");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        Assert.Empty((await client.GetFromJsonAsync<List<BookingResponse>>("/api/bookings/mine", ct))!);
    }

    private static Task<HttpResponseMessage> PostBookingAsync(
        HttpClient client, int roomId, decimal? amount, string? currency) =>
        client.PostAsJsonAsync(
            "/api/bookings",
            new { roomId, title = "Workshop", start = Start, end = End, amount, currency },
            TestContext.Current.CancellationToken);

    private static async Task<BookingResponse> CreateBookingAsync(HttpClient client, decimal amount, string currency)
    {
        using var response = await PostBookingAsync(client, PaidRoomId, amount, currency);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(booking);
        return booking;
    }

    private static async Task AssertValidationProblemAsync(HttpResponseMessage response, string expectedErrorKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Contains(expectedErrorKey, problem.Errors.Keys);
    }
}
