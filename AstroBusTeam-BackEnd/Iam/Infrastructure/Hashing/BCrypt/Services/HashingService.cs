using AstroBusTeamBackEnd.Iam.Application.Internal.OutboundServices;
using BCryptNet = BCrypt.Net.BCrypt;

namespace AstroBusTeamBackEnd.Iam.Infrastructure.Hashing.BCrypt.Services;

/// <summary>
///     Hashes and verifies passwords with BCrypt.
/// </summary>
public class HashingService : IHashingService
{
    private const int MinLength = 8;

    /// <inheritdoc />
    public string HashPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Password cannot be null, empty, or whitespace.", nameof(password));
        if (password.Length < MinLength)
            throw new ArgumentException($"Password must have at least {MinLength} characters.", nameof(password));
        return BCryptNet.HashPassword(password);
    }

    /// <inheritdoc />
    public bool VerifyPassword(string password, string passwordHash)
    {
        try
        {
            return BCryptNet.Verify(password, passwordHash);
        }
        catch (Exception)
        {
            // A hash that is not a valid BCrypt hash (for example an old PBKDF2 one) never matches.
            return false;
        }
    }
}
