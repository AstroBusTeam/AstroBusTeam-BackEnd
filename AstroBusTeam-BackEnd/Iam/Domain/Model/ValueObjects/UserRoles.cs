namespace AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;

/// <summary>
///     Roles supported by the platform.
/// </summary>
public static class UserRoles
{
    /// <summary>
    ///     Company administrator: manages users and the whole fleet.
    /// </summary>
    public const string Admin = "admin";

    /// <summary>
    ///     Company operator: manages the fleet and monitors alerts.
    /// </summary>
    public const string Operator = "operator";

    /// <summary>
    ///     Bus driver: runs shifts and emits alerts.
    /// </summary>
    public const string Driver = "driver";
}
