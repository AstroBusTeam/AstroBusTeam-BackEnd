using System.Globalization;
using System.Security.Claims;
using System.Text;
using AstroBusTeamBackEnd.Iam.Application.Internal.OutboundServices;
using AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;
using AstroBusTeamBackEnd.Iam.Infrastructure.Tokens.Jwt.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AstroBusTeamBackEnd.Iam.Infrastructure.Tokens.Jwt.Services;

/// <summary>
///     JWT implementation of <see cref="ITokenService" /> (HS256).
/// </summary>
public class TokenService : ITokenService
{
    private const string RoleClaim = "role";
    private const string DriverIdClaim = "driver_id";

    private readonly JsonWebTokenHandler handler = new();
    private readonly TokenSettings settings;
    private readonly SymmetricSecurityKey signingKey;

    public TokenService(IOptions<TokenSettings> options)
    {
        settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Secret) || settings.Secret.Length < TokenSettings.MinimumSecretLength)
            throw new InvalidOperationException(
                $"{TokenSettings.SectionName}:Secret must be configured with at least {TokenSettings.MinimumSecretLength} characters.");

        signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Secret));
    }

    /// <inheritdoc />
    public GeneratedToken GenerateToken(string subject, string name, string role, int? driverId)
    {
        var expiresAt = DateTime.UtcNow.AddHours(settings.ExpirationHours);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, subject),
            new(JwtRegisteredClaimNames.Name, name),
            new(RoleClaim, role)
        };
        if (driverId is not null)
            claims.Add(new Claim(DriverIdClaim, driverId.Value.ToString(CultureInfo.InvariantCulture)));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)
        };

        return new GeneratedToken(handler.CreateToken(descriptor), expiresAt);
    }

    /// <inheritdoc />
    public async Task<AuthenticatedPrincipal?> ValidateTokenAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;

        var parameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateIssuer = true,
            ValidIssuer = settings.Issuer,
            ValidateAudience = true,
            ValidAudience = settings.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
        };

        var result = await handler.ValidateTokenAsync(token, parameters);
        if (!result.IsValid) return null;

        var subject = ClaimValue(result.Claims, JwtRegisteredClaimNames.Sub);
        var name = ClaimValue(result.Claims, JwtRegisteredClaimNames.Name);
        var role = ClaimValue(result.Claims, RoleClaim);
        if (subject is null || name is null || role is null) return null;

        int? driverId = int.TryParse(ClaimValue(result.Claims, DriverIdClaim), NumberStyles.Integer,
            CultureInfo.InvariantCulture, out var parsedDriverId)
            ? parsedDriverId
            : null;

        return new AuthenticatedPrincipal(subject, name, role, driverId);
    }

    private static string? ClaimValue(IDictionary<string, object> claims, string key)
    {
        return claims.TryGetValue(key, out var value) ? Convert.ToString(value, CultureInfo.InvariantCulture) : null;
    }
}
