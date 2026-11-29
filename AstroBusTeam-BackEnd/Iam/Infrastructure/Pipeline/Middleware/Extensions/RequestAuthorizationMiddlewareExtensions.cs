using AstroBusTeamBackEnd.Iam.Infrastructure.Pipeline.Middleware.Components;

namespace AstroBusTeamBackEnd.Iam.Infrastructure.Pipeline.Middleware.Extensions;

/// <summary>
///     Extension to register <see cref="RequestAuthorizationMiddleware" /> in the pipeline.
/// </summary>
public static class RequestAuthorizationMiddlewareExtensions
{
    public static IApplicationBuilder UseRequestAuthorization(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<RequestAuthorizationMiddleware>();
    }
}
