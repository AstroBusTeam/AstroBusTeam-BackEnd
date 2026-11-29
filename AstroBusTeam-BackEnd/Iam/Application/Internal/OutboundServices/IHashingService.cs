namespace AstroBusTeamBackEnd.Iam.Application.Internal.OutboundServices;

/// <summary>
///     Outbound service that hashes and verifies passwords. Its implementation lives in the infrastructure layer.
/// </summary>
public interface IHashingService
{
    /// <summary>
    ///     Hashes a password.
    /// </summary>
    /// <param name="password">The password to hash. It must have at least 8 characters.</param>
    /// <returns>The hashed password.</returns>
    string HashPassword(string password);

    /// <summary>
    ///     Verifies a password against a hash.
    /// </summary>
    /// <param name="password">The password to verify.</param>
    /// <param name="passwordHash">The hash to verify against.</param>
    /// <returns>True if the password matches the hash, false otherwise (including a malformed hash).</returns>
    bool VerifyPassword(string password, string passwordHash);
}
