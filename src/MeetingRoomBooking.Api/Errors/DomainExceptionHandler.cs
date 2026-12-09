using MeetingRoomBooking.Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomBooking.Api.Errors;

/// <summary>
/// Translates expected domain exceptions into RFC 9457 ProblemDetails. Any other exception is left
/// to the exception handler middleware, which logs it and returns a 500 ProblemDetails without internal details.
/// </summary>
internal sealed class DomainExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;

    public DomainExceptionHandler(IProblemDetailsService problemDetailsService)
    {
        _problemDetailsService = problemDetailsService;
    }

    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails? problemDetails = exception switch
        {
            DomainValidationException validation => new ValidationProblemDetails(
                validation.Errors.ToDictionary(error => error.Key, error => error.Value))
            {
                Status = StatusCodes.Status400BadRequest,
            },
            InvalidPaymentNotificationException => new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = exception.Message },
            AuthenticationFailedException => new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Detail = exception.Message },
            ForbiddenException => new ProblemDetails { Status = StatusCodes.Status403Forbidden, Detail = exception.Message },
            NotFoundException => new ProblemDetails { Status = StatusCodes.Status404NotFound, Detail = exception.Message },
            ConflictException => new ProblemDetails { Status = StatusCodes.Status409Conflict, Detail = exception.Message },
            ExternalServiceException => new ProblemDetails { Status = StatusCodes.Status503ServiceUnavailable, Detail = exception.Message },
            _ => null,
        };

        if (problemDetails is null)
        {
            return ValueTask.FromResult(false);
        }

        httpContext.Response.StatusCode = problemDetails.Status!.Value;

        return _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception,
        });
    }
}
