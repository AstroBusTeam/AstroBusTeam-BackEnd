namespace AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;

/// <summary>
///     A signed token and the moment it expires.
/// </summary>
/// <param name="Value">The serialized JWT.</param>
/// <param name="ExpiresAt">The expiration instant in UTC.</param>
public sealed record GeneratedToken(string Value, DateTime ExpiresAt);
