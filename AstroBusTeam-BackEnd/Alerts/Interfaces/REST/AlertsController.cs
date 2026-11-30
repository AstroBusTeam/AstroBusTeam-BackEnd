using System.Net.Mime;
using AstroBusTeamBackEnd.Alerts.Application.Services;
using AstroBusTeamBackEnd.Alerts.Domain.Model.Queries;
using AstroBusTeamBackEnd.Alerts.Domain.Model.ValueObjects;
using AstroBusTeamBackEnd.Alerts.Domain.Model.Commands;
using AstroBusTeamBackEnd.Alerts.Interfaces.REST.Resources;
using AstroBusTeamBackEnd.Alerts.Interfaces.REST.Transform;
using AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;
using AstroBusTeamBackEnd.Iam.Infrastructure.Pipeline.Middleware.Attributes;
using AstroBusTeamBackEnd.Iam.Infrastructure.Pipeline.Middleware.Extensions;
using AstroBusTeamBackEnd.Resources;
using AstroBusTeamBackEnd.Shared.Domain.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace AstroBusTeamBackEnd.Alerts.Interfaces.REST;

/// <summary>
///     Alerts' controller. Company users (administrator and operator) manage every alert; a driver only sees,
///     emits and cancels his own alerts, identified by the <c>driver_id</c> claim of the token.
/// </summary>
/// <param name="alertCommandService">The Alert Command Service</param>
/// <param name="alertQueryService">The Alert Query Service</param>
/// <param name="localizer">String localizer for response messages</param>
/// <param name="logger">Logger for diagnostics and error reporting</param>
[ApiController]
[Route("api/v1/[controller]")]
[Produces(MediaTypeNames.Application.Json)]
[Tags("Alerts")]
public class AlertsController(
    IAlertCommandService alertCommandService,
    IAlertQueryService alertQueryService,
    IStringLocalizer<SharedResource> localizer,
    ILogger<AlertsController> logger)
    : ControllerBase
{
    /// <summary>
    ///     Creates an alert. When the caller is a driver, the driver, the status, the attempts and the creation time
    ///     are forced by the server and the values of the body are ignored.
    /// </summary>
    /// <param name="resource">CreateAlertResource resource</param>
    /// <param name="cancellationToken">Token to cancel the asynchronous operation.</param>
    /// <returns>
    ///     A response as an action result containing the created alert, or an error response if it was not created.
    /// </returns>
    [HttpPost]
    [ProducesResponseType(typeof(AlertResource), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> CreateAlert([FromBody] CreateAlertResource resource,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = CreateAlertCommandFromResourceAssembler.ToCommandFromResource(resource);

            var principal = HttpContext.GetPrincipal();
            if (!principal.IsStaff())
            {
                if (!principal.TryGetDriverId(out var ownDriverId)) return DriverIdentityMissing();

                if (command.ReceiverId <= 0) return BadRequest(localizer["InvalidAlertRequest"].Value);
                command = command with
                {
                    DriverId = ownDriverId,
                    Attempts = 1,
                    Status = AlertStatus.Pending,
                    CreatedAt = LocalClock.Now(),
                    ConfirmedAt = null,
                    ConfirmedBy = null
                };
            }

            var result = await alertCommandService.Handle(command, cancellationToken);
            return ActionResultFromCreateAlertResultAssembler.ToActionResultFromCreateAlertResult(
                result,
                this,
                localizer,
                nameof(GetAlertById));
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            logger.LogWarning(ex, "Validation failed while creating alert");
            return BadRequest(localizer["InvalidAlertRequest"].Value);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error while creating alert");
            return Problem(
                title: localizer["UnexpectedServerError"].Value,
                detail: localizer["UnexpectedErrorCreatingAlert"].Value,
                statusCode: 500);
        }
    }

    /// <summary>
    ///     Gets the alerts. Administrators and operators receive every alert and can filter by status and by driver.
    ///     A driver only receives his own alerts: any <c>driverId</c> sent by the client is ignored.
    /// </summary>
    /// <param name="status">Optional status filter (pending, confirmed or critical).</param>
    /// <param name="driverId">Optional driver filter. Only used for administrators and operators.</param>
    /// <param name="cancellationToken">Token to cancel the asynchronous operation.</param>
    /// <returns>A response as an action result containing the alerts.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<AlertResource>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> GetAlertsFromQuery(
        [FromQuery] string? status = null,
        [FromQuery] int? driverId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var principal = HttpContext.GetPrincipal();
            var effectiveDriverId = driverId;
            if (!principal.IsStaff())
            {
                if (!principal.TryGetDriverId(out var ownDriverId)) return DriverIdentityMissing();
                effectiveDriverId = ownDriverId;
            }

            var query = new GetAllAlertsQuery(status is null ? null : new AlertStatus(status), effectiveDriverId);
            var result = await alertQueryService.Handle(query, cancellationToken);
            return Ok(result.Select(AlertResourceFromEntityAssembler.ToResourceFromEntity));
        }
        catch (ArgumentException ex)
        {
            logger.LogWarning(ex, "Validation failed while querying alerts");
            return BadRequest(localizer["InvalidAlertQuery"].Value);
        }
    }

    /// <summary>
    ///     Gets an alert by its identifier. A driver only gets his own alerts; any other alert answers 404.
    /// </summary>
    /// <param name="id">The alert identifier.</param>
    /// <param name="cancellationToken">Token to cancel the asynchronous operation.</param>
    /// <returns>A response as an action result containing the alert, or 404 when it is not found.</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(AlertResource), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetAlertById(int id, CancellationToken cancellationToken = default)
    {
        var query = new GetAlertByIdQuery(id);
        var result = await alertQueryService.Handle(query, cancellationToken);
        if (result is null) return NotFound();

        var principal = HttpContext.GetPrincipal();
        if (!principal.IsStaff())
        {
            if (!principal.TryGetDriverId(out var ownDriverId)) return DriverIdentityMissing();
            if (!result.IsOwnedBy(ownDriverId)) return NotFound();
        }

        return Ok(AlertResourceFromEntityAssembler.ToResourceFromEntity(result));
    }

    /// <summary>
    ///     Updates an alert (confirm or resend). Only administrators and operators.
    /// </summary>
    /// <param name="id">The alert identifier.</param>
    /// <param name="resource">UpdateAlertResource resource</param>
    /// <param name="cancellationToken">Token to cancel the asynchronous operation.</param>
    /// <returns>A response as an action result containing the updated alert, or an error response.</returns>
    [Authorize("admin", "operator")]
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(AlertResource), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> UpdateAlert(int id, [FromBody] UpdateAlertResource resource,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = UpdateAlertCommandFromResourceAssembler.ToCommandFromResource(id, resource);
            var result = await alertCommandService.Handle(command, cancellationToken);
            return ActionResultFromUpdateAlertResultAssembler.ToActionResultFromUpdateAlertResult(result, this, localizer);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            logger.LogWarning(ex, "Validation failed while updating alert {Id}", id);
            return BadRequest(localizer["InvalidAlertRequest"].Value);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error while updating alert {Id}", id);
            return Problem(
                title: localizer["UnexpectedServerError"].Value,
                detail: localizer["UnexpectedErrorUpdatingAlert"].Value,
                statusCode: 500);
        }
    }

    /// <summary>
    ///     Deletes an alert. Administrators and operators can delete any alert. A driver can only cancel his own
    ///     alert, while it is pending and within the cancellation window (5 seconds plus a 2 second tolerance).
    /// </summary>
    /// <param name="id">The alert identifier.</param>
    /// <param name="cancellationToken">Token to cancel the asynchronous operation.</param>
    /// <returns>A response as an action result confirming the deletion, or an error response.</returns>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> DeleteAlert(int id, CancellationToken cancellationToken)
    {
        try
        {
            var principal = HttpContext.GetPrincipal();
            if (!principal.IsStaff())
            {
                if (!principal.TryGetDriverId(out var ownDriverId)) return DriverIdentityMissing();

                var alert = await alertQueryService.Handle(new GetAlertByIdQuery(id), cancellationToken);
                if (alert is null) return NotFound();

                if (!alert.IsOwnedBy(ownDriverId))
                    return Problem(
                        title: localizer["ForbiddenTitle"].Value,
                        detail: localizer["AlertNotOwnedDetail"].Value,
                        statusCode: 403);

                if (!alert.CanBeCancelledByDriver(LocalClock.Now()))
                    return Problem(
                        title: localizer["ForbiddenTitle"].Value,
                        detail: localizer["AlertCancelNotAllowedDetail"].Value,
                        statusCode: 403);
            }

            var command = new DeleteAlertCommand(id);
            var result = await alertCommandService.Handle(command, cancellationToken);
            return ActionResultFromDeleteAlertResultAssembler.ToActionResultFromDeleteAlertResult(result, this, localizer);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error while deleting alert {Id}", id);
            return Problem(
                title: localizer["UnexpectedServerError"].Value,
                detail: localizer["UnexpectedErrorDeletingAlert"].Value,
                statusCode: 500);
        }
    }

    // a driver without the driver_id claim cannot use the alerts endpoints
    private ObjectResult DriverIdentityMissing()
    {
        return Problem(
            title: localizer["ForbiddenTitle"].Value,
            detail: localizer["DriverIdentityMissingDetail"].Value,
            statusCode: 403);
    }
}
