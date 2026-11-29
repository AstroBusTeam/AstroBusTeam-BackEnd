using AstroBusTeamBackEnd.Iam.Application.Errors;
using AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;
using AstroBusTeamBackEnd.Resources;
using AstroBusTeamBackEnd.Shared.Application.Patterns;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace AstroBusTeamBackEnd.Iam.Interfaces.REST.Transform;

/// <summary>
///     Assembles an HTTP action result from the result of signing a user in.
/// </summary>
public static class ActionResultFromSignInResultAssembler
{
    public static ActionResult ToActionResultFromSignInResult(
        Result<AuthenticatedUser, SignInError> result,
        ControllerBase controller,
        IStringLocalizer<SharedResource> localizer) =>
        result switch
        {
            Result<AuthenticatedUser, SignInError>.Success success =>
                controller.Ok(AuthenticatedUserResourceFromValueObjectAssembler.ToResourceFromValueObject(success.Value)),
            Result<AuthenticatedUser, SignInError>.Failure failure =>
                failure.Error switch
                {
                    SignInError.InvalidCredentials =>
                        controller.Problem(
                            title: localizer["SignInUnauthorizedTitle"].Value,
                            detail: localizer["SignInInvalidCredentials"].Value,
                            statusCode: 401),
                    SignInError.InactiveUser =>
                        controller.Problem(
                            title: localizer["SignInForbiddenTitle"].Value,
                            detail: localizer["SignInInactiveUser"].Value,
                            statusCode: 403),
                    _ => controller.Problem(
                        title: localizer["UnexpectedServerError"].Value,
                        detail: localizer["UnexpectedErrorSigningIn"].Value,
                        statusCode: 500)
                },
            _ => controller.Problem(
                title: localizer["UnexpectedServerError"].Value,
                detail: localizer["UnexpectedErrorProcessingRequest"].Value,
                statusCode: 500)
        };
}
