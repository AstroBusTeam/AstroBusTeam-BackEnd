using AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;

namespace AstroBusTeamBackEnd.Iam.Application.Internal.OutboundServices;

/// <summary>
///     Generates and validates the bearer tokens.
/// </summary>
public interface ITokenService
{
    /// <summary>
    ///     Generates a signed token.
    /// </summary>
    /// <param name="subject">The token subject.</param>
    /// <param name="name">The username or employee code.</param>
    /// <param name="role">The role of the caller.</param>
    /// <param name="driverId">The driver id, when the caller is a driver.</param>
    /// <returns>The token and its expiration.</returns>
    GeneratedToken GenerateToken(string subject, string name, string role, int? driverId);

    /// <summary>
    ///     Validates a token.
    /// </summary>
    /// <param name="token">The serialized token.</param>
    /// <returns>The identity inside the token, or <c>null</c> when it is invalid or expired.</returns>
    Task<AuthenticatedPrincipal?> ValidateTokenAsync(string token);
}
