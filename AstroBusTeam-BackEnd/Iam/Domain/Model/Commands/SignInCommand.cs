namespace AstroBusTeamBackEnd.Iam.Domain.Model.Commands;

/// <summary>
///     Command to sign in with a username and a password.
/// </summary>
/// <param name="Username">The username.</param>
/// <param name="Password">The plain-text password.</param>
public record SignInCommand(string Username, string Password);
