using System.ComponentModel.DataAnnotations;

namespace AstroBusTeamBackEnd.Iam.Interfaces.REST.Resources;

/// <summary>
///     Credentials to sign in.
/// </summary>
/// <param name="Username">The username</param>
/// <param name="Password">The plain-text password</param>
public record SignInResource(
    [Required(ErrorMessage = "RequiredSignInUsername")]
    string Username,
    [Required(ErrorMessage = "RequiredSignInPassword")]
    string Password);
