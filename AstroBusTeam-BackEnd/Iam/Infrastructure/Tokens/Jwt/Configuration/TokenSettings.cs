namespace AstroBusTeamBackEnd.Iam.Infrastructure.Tokens.Jwt.Configuration;

/// <summary>
///     Settings used to sign and validate the JWT bearer tokens. In production the secret must come from the
///     environment variable <c>TokenSettings__Secret</c>.
/// </summary>
public class TokenSettings
{
    /// <summary>
    ///     Name of the configuration section.
    /// </summary>
    public const string SectionName = "TokenSettings";

    /// <summary>
    ///     Minimum length accepted for the signing secret (HS256 requires at least 256 bits).
    /// </summary>
    public const int MinimumSecretLength = 32;

    /// <summary>
    ///     Gets or sets the secret used to sign the tokens.
    /// </summary>
    public string Secret { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets how many hours a token remains valid.
    /// </summary>
    public int ExpirationHours { get; set; } = 8;

    /// <summary>
    ///     Gets or sets the issuer written in the tokens.
    /// </summary>
    public string Issuer { get; set; } = "SecurityBus";

    /// <summary>
    ///     Gets or sets the audience written in the tokens.
    /// </summary>
    public string Audience { get; set; } = "SecurityBusClients";
}
