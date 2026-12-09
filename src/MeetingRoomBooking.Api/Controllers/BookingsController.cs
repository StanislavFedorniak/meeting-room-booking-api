using MeetingRoomBooking.Api.Bookings;
using MeetingRoomBooking.Api.Security;
using MeetingRoomBooking.Services.Bookings;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomBooking.Api.Controllers;

[ApiController]
[Route("api/bookings")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
public sealed class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<BookingResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var actor = User.GetActor();
        var details = await _bookingService.GetByIdAsync(id, actor, cancellationToken);

        return Ok(BookingResponse.FromDetails(details, actor.UserId));
    }

    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<BookingResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BookingResponse>>> GetMine(CancellationToken cancellationToken)
    {
        var actor = User.GetActor();
        var bookings = await _bookingService.GetMineAsync(actor, cancellationToken);

        return Ok(bookings.Select(booking => BookingResponse.FromEntity(booking, actor.UserId)).ToList());
    }

    [HttpPost]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    public async Task<ActionResult<BookingResponse>> Create(
        CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var input = new CreateBookingInput(
            request.RoomId!.Value,
            request.Title!,
            request.Start!.Value.UtcDateTime,
            request.End!.Value.UtcDateTime,
            request.Amount,
            request.Currency);

        var actor = User.GetActor();
        var details = await _bookingService.CreateAsync(input, actor, cancellationToken);

        return CreatedAtAction(
            nameof(GetById), new { id = details.Booking.Id }, BookingResponse.FromDetails(details, actor.UserId));
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<BookingResponse>> Cancel(int id, CancellationToken cancellationToken)
    {
        var actor = User.GetActor();
        var booking = await _bookingService.CancelAsync(id, actor, cancellationToken);

        return Ok(BookingResponse.FromEntity(booking, actor.UserId));
    }
}
