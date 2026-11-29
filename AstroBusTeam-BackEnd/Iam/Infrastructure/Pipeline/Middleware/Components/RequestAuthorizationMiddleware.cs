using AstroBusTeamBackEnd.Iam.Application.Internal.OutboundServices;
using AstroBusTeamBackEnd.Iam.Domain.Model.ValueObjects;

namespace AstroBusTeamBackEnd.Iam.Infrastructure.Pipeline.Middleware.Components;

/// <summary>
///     Reads the <c>Authorization: Bearer</c> header, validates the token and, when it is valid, stores the
///     caller identity in <c>HttpContext.Items</c>. It never rejects the request by itself: the
///     <c>AuthorizeAttribute</c> filter decides whether the endpoint requires the identity.
/// </summary>
public class RequestAuthorizationMiddleware(RequestDelegate next, ILogger<RequestAuthorizationMiddleware> logger)
{
    private const string BearerPrefix = "Bearer ";

    public async Task InvokeAsync(HttpContext context, ITokenService tokenService)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var token = header[BearerPrefix.Length..].Trim();
            var principal = await tokenService.ValidateTokenAsync(token);
            if (principal is not null)
                context.Items[AuthenticatedPrincipal.HttpContextKey] = principal;
            else
                logger.LogWarning("Rejected an invalid or expired bearer token");
        }

        await next(context);
    }
}
