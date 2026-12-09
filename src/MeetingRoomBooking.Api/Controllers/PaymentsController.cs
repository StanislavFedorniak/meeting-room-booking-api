using MeetingRoomBooking.Api.Bookings;
using MeetingRoomBooking.Api.Payments;
using MeetingRoomBooking.Api.Security;
using MeetingRoomBooking.Core.Ports;
using MeetingRoomBooking.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomBooking.Api.Controllers;

[ApiController]
[Route("api/payments/{provider}")]
public sealed class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly IHostEnvironment _environment;

    public PaymentsController(IPaymentService paymentService, IHostEnvironment environment)
    {
        _paymentService = paymentService;
        _environment = environment;
    }

    /// <summary>
    /// Receives a payment notification from the provider. Authenticity is checked by the provider's signature;
    /// repeated notifications return 200 and change nothing.
    /// </summary>
    [HttpPost("notifications")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Notify(string provider, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var headers = Request.Headers.ToDictionary(
            header => header.Key, header => header.Value.ToString(), StringComparer.OrdinalIgnoreCase);

        await _paymentService.HandleNotificationAsync(
            provider, new RawPaymentNotification(body, headers), cancellationToken);

        return Ok();
    }

    /// <summary>
    /// Development only: makes a provider that supports simulation (mock) send a signed notification for one of the
    /// current user's payments, and returns the booking afterwards.
    /// </summary>
    [HttpPost("{reference}/simulate")]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<BookingResponse>> Simulate(
        string provider, string reference, SimulatePaymentRequest request, CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        var actor = User.GetActor();
        var booking = await _paymentService.SimulateAsync(
            provider, reference, request.Outcome!.Value, actor, cancellationToken);

        return Ok(BookingResponse.FromEntity(booking, actor.UserId));
    }
}
