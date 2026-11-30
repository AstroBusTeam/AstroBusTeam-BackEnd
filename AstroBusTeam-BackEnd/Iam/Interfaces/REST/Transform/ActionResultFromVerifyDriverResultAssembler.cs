using AstroBusTeamBackEnd.Iam.Application.Errors;
using AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;
using AstroBusTeamBackEnd.Resources;
using AstroBusTeamBackEnd.Shared.Application.Patterns;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace AstroBusTeamBackEnd.Iam.Interfaces.REST.Transform;

/// <summary>
///     Assembles an HTTP action result from the result of the command handling to verify a driver in the application layer.
/// </summary>
public static class ActionResultFromVerifyDriverResultAssembler
{
    /// <summary>
    ///     Assembles an <see cref="ActionResult" /> from the result of a verify driver operation.
    /// </summary>
    /// <param name="result">The application result produced by the application layer after handling the command.</param>
    /// <param name="controller">The controller used to produce HTTP-specific action results.</param>
    /// <param name="localizer">The string localizer used for API response messages.</param>
    /// <returns>The HTTP action result corresponding to the application outcome.</returns>
    public static ActionResult ToActionResultFromVerifyDriverResult(
        Result<DriverIdentity, VerifyDriverError> result,
        ControllerBase controller,
        IStringLocalizer<SharedResource> localizer) =>
        result switch
        {
            Result<DriverIdentity, VerifyDriverError>.Success success =>
                controller.Ok(DriverIdentityResourceFromValueObjectAssembler.ToResourceFromValueObject(success.Value)),

            Result<DriverIdentity, VerifyDriverError>.Failure failure =>
                failure.Error switch
                {
                    VerifyDriverError.DriverNotFound =>
                        controller.NotFound(localizer["VerifyDriverNotFound"].Value),

                    VerifyDriverError.DriverNotActive =>
                        Forbidden(controller, localizer["VerifyDriverForbiddenTitle"].Value, localizer["VerifyDriverNotActive"].Value,
                            "driver-not-active"),

                    VerifyDriverError.NoActiveAssignment =>
                        Forbidden(controller, localizer["VerifyDriverForbiddenTitle"].Value, localizer["VerifyDriverNoActiveAssignment"].Value,
                            "no-active-assignment"),

                    VerifyDriverError.AssignedVehicleNotFound =>
                        Forbidden(controller, localizer["VerifyDriverForbiddenTitle"].Value, localizer["VerifyDriverAssignedVehicleNotFound"].Value,
                            "assigned-vehicle-not-found"),

                    _ => controller.Problem(
                        title: localizer["UnexpectedServerError"].Value,
                        detail: localizer["UnexpectedErrorVerifyingDriver"].Value,
                        statusCode: 500)
                },

            _ => controller.Problem(
                title: localizer["UnexpectedServerError"].Value,
                detail: localizer["UnexpectedErrorProcessingRequest"].Value,
                statusCode: 500)
        };

    private static ActionResult Forbidden(ControllerBase controller, string title, string detail, string code)
    {
        var problem = new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = title, Detail = detail };
        problem.Extensions["code"] = code;
        return controller.StatusCode(StatusCodes.Status403Forbidden, problem);
    }
}
