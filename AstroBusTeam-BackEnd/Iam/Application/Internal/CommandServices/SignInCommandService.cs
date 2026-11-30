using AstroBusTeamBackEnd.Iam.Application.Errors;
using AstroBusTeamBackEnd.Iam.Application.Internal.OutboundServices;
using AstroBusTeamBackEnd.Iam.Application.Services;
using AstroBusTeamBackEnd.Iam.Domain.Model.Commands;
using AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;
using AstroBusTeamBackEnd.Iam.Domain.Repositories;
using AstroBusTeamBackEnd.Shared.Application.Patterns;
using AstroBusTeamBackEnd.Shared.Domain.Repositories;

namespace AstroBusTeamBackEnd.Iam.Application.Internal.CommandServices;

/// <summary>
///     Application service that signs a user in: it checks the credentials, registers the login and issues a token.
/// </summary>
/// <param name="repository">Repository of users.</param>
/// <param name="unitOfWork">Unit of work used to persist the last login date.</param>
/// <param name="tokenService">Service that issues the bearer token.</param>
/// <param name="logger">Logger for diagnostic and error reporting.</param>
public class SignInCommandService(
    IUserRepository repository,
    IUnitOfWork unitOfWork,
    IHashingService hashingService,
    ITokenService tokenService,
    ILogger<SignInCommandService> logger)
    : ISignInCommandService
{
    /// <inheritdoc />
    public async Task<Result<AuthenticatedUser, SignInError>> Handle(SignInCommand command,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await repository.FindByUsernameAsync(command.Username.Trim(), cancellationToken);
            // An unknown username and a wrong password return the same error on purpose,
            // so the response does not reveal which usernames exist. The active check runs
            // only after the password is verified, for the same reason.
            if (user is null || !hashingService.VerifyPassword(command.Password, user.PasswordHash))
            {
                logger.LogWarning("Sign-in failed: invalid credentials");
                return new Result<AuthenticatedUser, SignInError>.Failure(SignInError.InvalidCredentials);
            }

            if (!user.Active)
            {
                logger.LogWarning("Sign-in failed: user {UserId} is not active", user.Id);
                return new Result<AuthenticatedUser, SignInError>.Failure(SignInError.InactiveUser);
            }

            user.RegisterLogin();
            await unitOfWork.CompleteAsync(cancellationToken);

            var token = tokenService.GenerateToken(user.Id.ToString(), user.Username, user.Role, user.DriverId);
            return new Result<AuthenticatedUser, SignInError>.Success(
                new AuthenticatedUser(user.Id, user.Username, user.Role, user.DriverId, token.Value, token.ExpiresAt));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error while signing in");
            return new Result<AuthenticatedUser, SignInError>.Failure(SignInError.UnexpectedError);
        }
    }
}
