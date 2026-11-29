namespace AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;

/// <summary>
///     Identity extracted from a valid bearer token.
/// </summary>
/// <param name="Subject">The token subject (user id or driver id).</param>
/// <param name="Name">The username or the employee code.</param>
/// <param name="Role">The role of the caller.</param>
/// <param name="DriverId">The driver id when the caller is a driver.</param>
public sealed record AuthenticatedPrincipal(string Subject, string Name, string Role, int? DriverId)
{
    /// <summary>
    ///     Key under which the principal is stored in <c>HttpContext.Items</c>.
    /// </summary>
    public const string HttpContextKey = "AuthenticatedPrincipal";
}
