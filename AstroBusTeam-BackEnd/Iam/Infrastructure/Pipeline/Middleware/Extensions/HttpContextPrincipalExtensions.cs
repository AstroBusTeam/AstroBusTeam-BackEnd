using AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;

namespace AstroBusTeamBackEnd.Iam.Infrastructure.Pipeline.Middleware.Extensions;

/// <summary>
///     Helpers to read the caller identity that <c>RequestAuthorizationMiddleware</c> stored from the bearer token.
/// </summary>
public static class HttpContextPrincipalExtensions
{
    /// <summary>
    ///     Gets the identity extracted from the bearer token, or <c>null</c> when there is none.
    /// </summary>
    public static AuthenticatedPrincipal? GetPrincipal(this HttpContext context)
    {
        return context.Items[AuthenticatedPrincipal.HttpContextKey] as AuthenticatedPrincipal;
    }

    /// <summary>
    ///     Indicates whether the caller belongs to the company (administrator or operator).
    /// </summary>
    public static bool IsStaff(this AuthenticatedPrincipal? principal)
    {
        return principal is not null && (principal.Role == UserRoles.Admin || principal.Role == UserRoles.Operator);
    }

    /// <summary>
    ///     Gets the <c>driver_id</c> claim of the token. Returns <c>false</c> when the token does not carry it.
    /// </summary>
    public static bool TryGetDriverId(this AuthenticatedPrincipal? principal, out int driverId)
    {
        driverId = principal?.DriverId ?? 0;
        return driverId > 0;
    }
}
