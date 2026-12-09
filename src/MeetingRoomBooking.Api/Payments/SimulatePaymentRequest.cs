using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using MeetingRoomBooking.Core.Enums;

namespace MeetingRoomBooking.Api.Payments;

public sealed record SimulatePaymentRequest
{
    public SimulatePaymentRequest(PaymentOutcome? outcome)
    {
        Outcome = outcome;
    }

    /// <summary><c>Succeeded</c> or <c>Failed</c>.</summary>
    [Required]
    [JsonConverter(typeof(JsonStringEnumConverter<PaymentOutcome>))]
    public PaymentOutcome? Outcome { get; init; }
}
