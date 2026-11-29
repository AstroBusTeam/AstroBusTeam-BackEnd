namespace AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;

/// <summary>
///     Result of a successful sign-in: the user data and the issued token.
/// </summary>
public sealed record AuthenticatedUser(
    int UserId,
    string Username,
    string Role,
    int? DriverId,
    string Token,
    DateTime ExpiresAt);
