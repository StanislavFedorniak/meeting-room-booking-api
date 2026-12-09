using System.Net;
using System.Net.Http.Json;
using System.Text;
using MeetingRoomBooking.Api.Bookings;
using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Core.Ports;

namespace MeetingRoomBooking.Api.IntegrationTests;

public sealed class PaymentsTests : IAsyncLifetime
{
    private const int PaidRoomId = 4;
    private const string Start = "2026-12-10T10:00:00Z";
    private const string End = "2026-12-10T11:00:00Z";
    private const decimal Amount = 25m;
    private const string Currency = "EUR";

    private static readonly TimeSpan PendingTimeout = TimeSpan.FromMinutes(15);

    private readonly PostgresApiFactory _factory;

    public PaymentsTests(PostgresApiFactory factory)
    {
        _factory = factory;
    }

    public async ValueTask InitializeAsync()
    {
        await _factory.ResetAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task CreateBooking_PaidRoom_StartsPendingMockPaymentWithCheckoutUrl()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        var booking = await CreatePaidBookingAsync(client);

        var payment = booking.Payment;
        Assert.NotNull(payment);
        Assert.Equal("mock", payment.Provider);
        Assert.Equal("Pending", payment.Status);
        Assert.StartsWith("mock_", payment.Reference);
        Assert.EndsWith(payment.Reference, payment.CheckoutUrl);
        Assert.Null(payment.CompletedAtUtc);

        var stored = await _factory.GetPaymentAsync(payment.Reference, TestContext.Current.CancellationToken);
        Assert.Equal(Amount, stored.Amount);
        Assert.Equal(Currency, stored.Currency);
        Assert.Equal(25.00m, stored.AmountEur);
    }

    [Fact]
    public async Task SimulatePayment_Success_ConfirmsBooking()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        var ct = TestContext.Current.CancellationToken;
        var booking = await CreatePaidBookingAsync(client);

        using var response = await SimulateAsync(client, booking.Payment!.Reference, "Succeeded");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Confirmed", (await response.Content.ReadFromJsonAsync<BookingResponse>(ct))?.Status);

        var reloaded = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);
        Assert.Equal("Confirmed", reloaded?.Status);
        Assert.Null(reloaded?.PaymentDueAtUtc);
        Assert.Equal("Succeeded", reloaded?.Payment?.Status);
        Assert.Equal(PostgresApiFactory.DefaultUtcNow.UtcDateTime, reloaded?.Payment?.CompletedAtUtc);
    }

    [Fact]
    public async Task SimulatePayment_Failure_MarksBookingPaymentFailedAndFreesTheSlot()
    {
        using var alice = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var bob = await _factory.CreateAuthenticatedClientAsync(TestUsers.Bob);
        var ct = TestContext.Current.CancellationToken;
        var booking = await CreatePaidBookingAsync(alice);

        using var response = await SimulateAsync(alice, booking.Payment!.Reference, "Failed");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var reloaded = await alice.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);
        Assert.Equal("PaymentFailed", reloaded?.Status);
        Assert.Equal("Failed", reloaded?.Payment?.Status);

        var replacement = await CreatePaidBookingAsync(bob);
        Assert.Equal("PendingPayment", replacement.Status);
    }

    [Fact]
    public async Task SimulatePayment_OtherUsersPayment_Returns404()
    {
        using var alice = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var bob = await _factory.CreateAuthenticatedClientAsync(TestUsers.Bob);
        var booking = await CreatePaidBookingAsync(alice);

        using var response = await SimulateAsync(bob, booking.Payment!.Reference, "Succeeded");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var reloaded = await alice.GetFromJsonAsync<BookingResponse>(
            $"/api/bookings/{booking.Id}", TestContext.Current.CancellationToken);
        Assert.Equal("PendingPayment", reloaded?.Status);
    }

    [Fact]
    public async Task Notification_RepeatedSuccessAndLaterFailure_Return200AndChangeNothing()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var provider = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var booking = await CreatePaidBookingAsync(client);
        var reference = booking.Payment!.Reference;
        var success = _factory.CreateMockNotification(reference, PaymentOutcome.Succeeded, Amount, Currency);
        var failure = _factory.CreateMockNotification(reference, PaymentOutcome.Failed, Amount, Currency);

        using var first = await PostNotificationAsync(provider, success);
        var afterFirst = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);

        _factory.Time.UtcNow = PostgresApiFactory.DefaultUtcNow + TimeSpan.FromMinutes(1);
        using var duplicate = await PostNotificationAsync(provider, success);
        using var late = await PostNotificationAsync(provider, failure);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.OK, late.StatusCode);

        var afterAll = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);
        Assert.Equal("Confirmed", afterAll?.Status);
        Assert.Equal(afterFirst?.Payment, afterAll?.Payment);

        var stored = await _factory.GetPaymentAsync(reference, ct);
        Assert.Equal(3, stored.Notifications.Count);
        Assert.Single(stored.Notifications, notification => notification.Applied);
    }

    [Fact]
    public async Task Notification_InvalidOrMissingSignature_Returns400WithoutSideEffects()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var provider = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var booking = await CreatePaidBookingAsync(client);
        var reference = booking.Payment!.Reference;
        var success = _factory.CreateMockNotification(reference, PaymentOutcome.Succeeded, Amount, Currency);
        var failure = _factory.CreateMockNotification(reference, PaymentOutcome.Failed, Amount, Currency);

        var tampered = new RawPaymentNotification(success.Body, failure.Headers);
        var unsigned = new RawPaymentNotification(success.Body, new Dictionary<string, string>());

        using var tamperedResponse = await PostNotificationAsync(provider, tampered);
        using var unsignedResponse = await PostNotificationAsync(provider, unsigned);

        Assert.Equal(HttpStatusCode.BadRequest, tamperedResponse.StatusCode);
        Assert.Equal("application/problem+json", tamperedResponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.BadRequest, unsignedResponse.StatusCode);

        var reloaded = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);
        Assert.Equal("PendingPayment", reloaded?.Status);
        Assert.Equal("Pending", reloaded?.Payment?.Status);
        Assert.Empty((await _factory.GetPaymentAsync(reference, ct)).Notifications);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Notification_SuccessAfterPaymentDeadline_DoesNotConfirmAndRequiresRefund(bool sweptBefore)
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var provider = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var booking = await CreatePaidBookingAsync(client);

        _factory.Time.UtcNow = PostgresApiFactory.DefaultUtcNow + PendingTimeout;
        if (sweptBefore)
        {
            await _factory.RunExpirySweepAsync(ct);
        }

        using var response = await PostNotificationAsync(
            provider,
            _factory.CreateMockNotification(booking.Payment!.Reference, PaymentOutcome.Succeeded, Amount, Currency));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var reloaded = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);
        Assert.Equal("Expired", reloaded?.Status);
        Assert.Equal("RefundRequired", reloaded?.Payment?.Status);
    }

    [Fact]
    public async Task Notification_SuccessForDifferentAmount_FailsBookingAndRequiresRefund()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);
        using var provider = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var booking = await CreatePaidBookingAsync(client);

        using var response = await PostNotificationAsync(
            provider,
            _factory.CreateMockNotification(booking.Payment!.Reference, PaymentOutcome.Succeeded, 1m, Currency));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var reloaded = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}", ct);
        Assert.Equal("PaymentFailed", reloaded?.Status);
        Assert.Equal("RefundRequired", reloaded?.Payment?.Status);
    }

    [Fact]
    public async Task Notification_UnknownProviderOrPayment_Returns404()
    {
        using var provider = _factory.CreateClient();
        var notification = _factory.CreateMockNotification("mock_unknown", PaymentOutcome.Succeeded, Amount, Currency);

        using var unknownProvider = await PostNotificationAsync(provider, notification, "paypal");
        using var unknownPayment = await PostNotificationAsync(provider, notification);

        Assert.Equal(HttpStatusCode.NotFound, unknownProvider.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownPayment.StatusCode);
    }

    private static async Task<BookingResponse> CreatePaidBookingAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/bookings",
            new { roomId = PaidRoomId, title = "Workshop", start = Start, end = End, amount = Amount, currency = Currency },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(booking);
        return booking;
    }

    private static Task<HttpResponseMessage> SimulateAsync(HttpClient client, string reference, string outcome) =>
        client.PostAsJsonAsync(
            $"/api/payments/mock/{reference}/simulate", new { outcome }, TestContext.Current.CancellationToken);

    private static async Task<HttpResponseMessage> PostNotificationAsync(
        HttpClient client, RawPaymentNotification notification, string provider = "mock")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/payments/{provider}/notifications")
        {
            Content = new StringContent(notification.Body, Encoding.UTF8, "application/json"),
        };

        foreach (var (name, value) in notification.Headers)
        {
            request.Headers.Add(name, value);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
