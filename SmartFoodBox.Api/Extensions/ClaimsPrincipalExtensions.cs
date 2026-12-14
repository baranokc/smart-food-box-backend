using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace SmartFoodBox.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Returns the authenticated user's id from the JWT, or null if it is missing or invalid.</summary>
    public static Guid? GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    /// <summary>
    /// Returns the authenticated user's id. Endpoints using this are behind [Authorize] and every
    /// issued token carries the id, so a missing id means a malformed token.
    /// </summary>
    public static Guid GetRequiredUserId(this ClaimsPrincipal user) =>
        user.GetUserId() ?? throw new UnauthorizedAccessException("Token does not contain a valid user id.");
}
