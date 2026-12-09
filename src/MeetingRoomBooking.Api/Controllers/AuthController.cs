using MeetingRoomBooking.Api.Auth;
using MeetingRoomBooking.Api.Security;
using MeetingRoomBooking.Api.Users;
using MeetingRoomBooking.Services.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomBooking.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly JwtTokenIssuer _tokenIssuer;

    public AuthController(IAuthService authService, JwtTokenIssuer tokenIssuer)
    {
        _authService = authService;
        _tokenIssuer = tokenIssuer;
    }

    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await _authService.ValidateCredentialsAsync(request.Email!, request.Password!, cancellationToken);
        var token = _tokenIssuer.Issue(user);

        return Ok(new LoginResponse(token.Value, token.ExpiresAtUtc, UserResponse.FromEntity(user)));
    }

    [HttpPost("register")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var input = new RegisterUserInput(request.Email!, request.Password!, request.DisplayName!);

        var user = await _authService.RegisterAsync(input, cancellationToken);

        return CreatedAtAction(
            nameof(UsersController.GetCurrentUser), "Users", routeValues: null, UserResponse.FromEntity(user));
    }
}
