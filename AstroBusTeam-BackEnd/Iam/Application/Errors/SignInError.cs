namespace AstroBusTeamBackEnd.Iam.Application.Errors;

/// <summary>
///     Errors that can occur while signing in.
/// </summary>
public enum SignInError
{
    InvalidCredentials,

    InactiveUser,

    UnexpectedError
}
