using MeetingRoomBooking.Api.Security;
using MeetingRoomBooking.Api.Users;
using MeetingRoomBooking.Services.Users;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomBooking.Api.Controllers;

[ApiController]
[Route("api/users")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("me")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserResponse>> GetCurrentUser(CancellationToken cancellationToken)
    {
        var user = await _userService.GetByIdAsync(User.GetUserId(), cancellationToken);

        return Ok(UserResponse.FromEntity(user));
    }
}
