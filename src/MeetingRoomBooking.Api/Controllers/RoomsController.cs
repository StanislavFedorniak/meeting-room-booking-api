using System.ComponentModel.DataAnnotations;
using MeetingRoomBooking.Api.Bookings;
using MeetingRoomBooking.Api.Rooms;
using MeetingRoomBooking.Api.Security;
using MeetingRoomBooking.Services.Bookings;
using MeetingRoomBooking.Services.Rooms;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomBooking.Api.Controllers;

[ApiController]
[Route("api/rooms")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
public sealed class RoomsController : ControllerBase
{
    private readonly IRoomService _roomService;
    private readonly IBookingService _bookingService;

    public RoomsController(IRoomService roomService, IBookingService bookingService)
    {
        _roomService = roomService;
        _bookingService = bookingService;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RoomResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RoomResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var rooms = await _roomService.GetAllAsync(cancellationToken);

        return Ok(rooms.Select(RoomResponse.FromEntity).ToList());
    }

    /// <param name="roomId">The room.</param>
    /// <param name="date">UTC day in <c>YYYY-MM-DD</c> format.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    [HttpGet("{roomId:int}/bookings")]
    [ProducesResponseType<IReadOnlyList<BookingResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<BookingResponse>>> GetBookings(
        int roomId, [FromQuery, Required] DateOnly? date, CancellationToken cancellationToken)
    {
        var bookings = await _bookingService.GetRoomScheduleAsync(roomId, date!.Value, cancellationToken);

        var currentUserId = User.GetUserId();

        return Ok(bookings.Select(booking => BookingResponse.FromEntity(booking, currentUserId)).ToList());
    }
}
