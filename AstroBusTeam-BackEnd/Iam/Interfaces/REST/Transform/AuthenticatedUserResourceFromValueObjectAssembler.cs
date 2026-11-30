using AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;
using AstroBusTeamBackEnd.Iam.Interfaces.REST.Resources;

namespace AstroBusTeamBackEnd.Iam.Interfaces.REST.Transform;

/// <summary>
///     Assembles an AuthenticatedUserResource from an AuthenticatedUser value object.
/// </summary>
public static class AuthenticatedUserResourceFromValueObjectAssembler
{
    public static AuthenticatedUserResource ToResourceFromValueObject(AuthenticatedUser user) =>
        new(user.UserId, user.Username, user.Role, user.DriverId, user.Token, user.ExpiresAt);
}
