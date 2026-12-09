using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Core.Exceptions;
using MeetingRoomBooking.Core.Ports;
using Microsoft.Extensions.Options;

namespace MeetingRoomBooking.Integrations.Payments;

/// <summary>
/// A local payment provider without a real checkout. A notification is a JSON body
/// <c>{"reference","status":"succeeded|failed","amount","currency"}</c> signed with a hex HMAC-SHA256 of the body
/// in the <see cref="SignatureHeader"/> header.
/// </summary>
internal sealed class MockPaymentProvider : IPaymentProvider, IPaymentSimulator
{
    public const string ProviderName = "mock";
    public const string SignatureHeader = "X-Mock-Signature";

    private const string SucceededStatus = "succeeded";
    private const string FailedStatus = "failed";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly MockPaymentOptions _options;

    public MockPaymentProvider(IOptions<MockPaymentOptions> options)
    {
        _options = options.Value;
    }

    public string Name => ProviderName;

    public Task<PaymentSession> StartPaymentAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        var reference = $"mock_{Guid.NewGuid():N}";
        var checkoutUrl = new Uri(new Uri(_options.CheckoutBaseUrl), reference).ToString();

        return Task.FromResult(new PaymentSession(reference, checkoutUrl));
    }

    public PaymentNotification ParseNotification(RawPaymentNotification notification)
    {
        if (!notification.Headers.TryGetValue(SignatureHeader, out var signature)
            || !HasValidSignature(notification.Body, signature))
        {
            throw InvalidPaymentNotificationException.InvalidSignature();
        }

        var body = Deserialize(notification.Body);
        if (body is not { Reference: { Length: > 0 } reference, Amount: > 0m and var amount, Currency: { } currency }
            || currency.Length != 3
            || !currency.All(char.IsAsciiLetterUpper))
        {
            throw InvalidPaymentNotificationException.Malformed();
        }

        var outcome = body.Status switch
        {
            SucceededStatus => PaymentOutcome.Succeeded,
            FailedStatus => PaymentOutcome.Failed,
            _ => throw InvalidPaymentNotificationException.Malformed(),
        };

        return new PaymentNotification(reference, outcome, amount, currency);
    }

    public RawPaymentNotification CreateNotification(PaymentNotification notification)
    {
        var body = JsonSerializer.Serialize(
            new MockNotification
            {
                Reference = notification.ProviderReference,
                Status = notification.Outcome == PaymentOutcome.Succeeded ? SucceededStatus : FailedStatus,
                Amount = notification.Amount,
                Currency = notification.Currency,
            },
            JsonOptions);

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [SignatureHeader] = Convert.ToHexStringLower(Sign(body)),
        };

        return new RawPaymentNotification(body, headers);
    }

    private static MockNotification? Deserialize(string body)
    {
        try
        {
            return JsonSerializer.Deserialize<MockNotification>(body, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private bool HasValidSignature(string body, string signature)
    {
        byte[] actual;
        try
        {
            actual = Convert.FromHexString(signature);
        }
        catch (FormatException)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(Sign(body), actual);
    }

    private byte[] Sign(string body) =>
        HMACSHA256.HashData(Encoding.UTF8.GetBytes(_options.SigningKey), Encoding.UTF8.GetBytes(body));

    private sealed class MockNotification
    {
        public string? Reference { get; set; }

        public string? Status { get; set; }

        public decimal? Amount { get; set; }

        public string? Currency { get; set; }
    }
}
