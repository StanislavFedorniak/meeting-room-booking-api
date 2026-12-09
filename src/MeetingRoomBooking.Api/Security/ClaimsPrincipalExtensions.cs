using System.Globalization;
using System.Security.Claims;

namespace MeetingRoomBooking.Api.Security;

internal static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The id of the authenticated user from the <c>sub</c> claim.
    /// </summary>
    /// <exception cref="InvalidOperationException">The principal carries no valid user id.</exception>
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(AuthClaimTypes.UserId);

        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var userId)
            ? userId
            : throw new InvalidOperationException("The authenticated principal has no valid user id claim.");
    }
}
