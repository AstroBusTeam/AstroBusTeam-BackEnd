using System.Net.Mime;
using AstroBusTeamBackEnd.Iam.Application.Services;
using AstroBusTeamBackEnd.Iam.Infrastructure.Pipeline.Middleware.Attributes;
using AstroBusTeamBackEnd.Iam.Interfaces.REST.Resources;
using AstroBusTeamBackEnd.Iam.Interfaces.REST.Transform;
using AstroBusTeamBackEnd.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace AstroBusTeamBackEnd.Iam.Interfaces.REST;

/// <summary>
///     Controller that issues bearer tokens for company users (administrators and operators) and for
///     users linked to a driver.
/// </summary>
/// <param name="signInCommandService">Application service that signs a user in.</param>
/// <param name="localizer">The string localizer used for API response messages.</param>
/// <param name="logger">Logger for diagnostic and error reporting.</param>
[ApiController]
[Route("api/v1/[controller]")]
[Produces(MediaTypeNames.Application.Json)]
[Tags("Authentication")]
public class TokensController(
    ISignInCommandService signInCommandService,
    IStringLocalizer<SharedResource> localizer,
    ILogger<TokensController> logger)
    : ControllerBase
{
    /// <summary>
    ///     Signs a user in with a username and a password and returns a bearer token.
    /// </summary>
    /// <param name="resource">The credentials.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The authenticated user with its token.</returns>
    [AllowAnonymous]
    [HttpPost]
    [ProducesResponseType(typeof(AuthenticatedUserResource), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> CreateToken([FromBody] SignInResource resource,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = SignInCommandFromResourceAssembler.ToCommandFromResource(resource);
            var result = await signInCommandService.Handle(command, cancellationToken);
            return ActionResultFromSignInResultAssembler.ToActionResultFromSignInResult(result, this, localizer);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error while creating a token");
            return Problem(
                title: localizer["UnexpectedServerError"].Value,
                detail: localizer["UnexpectedErrorSigningIn"].Value,
                statusCode: 500);
        }
    }
}
