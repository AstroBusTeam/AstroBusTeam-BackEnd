using AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;
using AstroBusTeamBackEnd.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Localization;

namespace AstroBusTeamBackEnd.Iam.Infrastructure.Pipeline.Middleware.Attributes;

/// <summary>
///     Requires a valid bearer token. When roles are given, the caller must have one of them.
///     It is registered as a global filter, so every endpoint is protected unless it is marked with
///     <see cref="AllowAnonymousAttribute" />. Responds <c>401</c> without a valid token and <c>403</c> when the
///     role is not allowed.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class AuthorizeAttribute : Attribute, IAuthorizationFilter
{
    public AuthorizeAttribute(params string[] roles)
    {
        Roles = roles;
    }

    /// <summary>
    ///     Gets the roles allowed to call the endpoint. Empty means any authenticated caller.
    /// </summary>
    public string[] Roles { get; }

    /// <inheritdoc />
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var allowAnonymous = context.ActionDescriptor.EndpointMetadata.OfType<AllowAnonymousAttribute>().Any();
        if (allowAnonymous) return;

        var localizer = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

        if (context.HttpContext.Items[AuthenticatedPrincipal.HttpContextKey] is not AuthenticatedPrincipal principal)
        {
            context.Result = ProblemResult(StatusCodes.Status401Unauthorized, localizer["UnauthorizedTitle"].Value,
                localizer["UnauthorizedDetail"].Value);
            return;
        }

        if (Roles.Length > 0 && !Roles.Contains(principal.Role))
            context.Result = ProblemResult(StatusCodes.Status403Forbidden, localizer["ForbiddenTitle"].Value,
                localizer["ForbiddenDetail"].Value);
    }

    private static ObjectResult ProblemResult(int statusCode, string title, string detail)
    {
        var problem = new ProblemDetails { Status = statusCode, Title = title, Detail = detail };
        var result = new ObjectResult(problem) { StatusCode = statusCode };
        result.ContentTypes.Add("application/problem+json");
        return result;
    }
}
