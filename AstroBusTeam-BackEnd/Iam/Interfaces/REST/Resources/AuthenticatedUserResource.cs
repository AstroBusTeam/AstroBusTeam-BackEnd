namespace AstroBusTeamBackEnd.Iam.Interfaces.REST.Resources;

/// <summary>
///     Represents an authenticated user together with the bearer token issued to it.
/// </summary>
/// <param name="UserId">The user identifier</param>
/// <param name="Username">The username</param>
/// <param name="Role">The role of the user</param>
/// <param name="DriverId">The driver identifier, when the user is a driver</param>
/// <param name="Token">The bearer token</param>
/// <param name="ExpiresAt">The instant in UTC when the token expires</param>
public record AuthenticatedUserResource(
    int UserId,
    string Username,
    string Role,
    int? DriverId,
    string Token,
    DateTime ExpiresAt);
