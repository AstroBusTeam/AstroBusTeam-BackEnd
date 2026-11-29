using AstroBusTeamBackEnd.Iam.Application.Errors;
using AstroBusTeamBackEnd.Iam.Domain.Model.Commands;
using AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;
using AstroBusTeamBackEnd.Shared.Application.Patterns;

namespace AstroBusTeamBackEnd.Iam.Application.Services;

/// <summary>
///     Application service that signs a user in with a username and a password.
/// </summary>
public interface ISignInCommandService
{
    /// <summary>
    ///     Handles a sign-in command.
    /// </summary>
    /// <param name="command">The sign-in command.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The authenticated user with its token, or the reason the sign-in failed.</returns>
    Task<Result<AuthenticatedUser, SignInError>> Handle(SignInCommand command,
        CancellationToken cancellationToken = default);
}
