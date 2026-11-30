using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AstroBusTeamBackEnd.Shared.Infrastructure.Interfaces.ASP.OpenApi;

/// <summary>
///     Adds the JWT bearer security scheme to the OpenAPI document so Scalar shows the Authorize option.
/// </summary>
public sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        var schemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            ["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                In = ParameterLocation.Header,
                BearerFormat = "JWT",
                Description = "Paste the token returned by POST /api/v1/tokens or by POST /api/v1/authentication/driver-verification."
            }
        };
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes = schemes;

        foreach (var path in document.Paths.Values)
        {
            if (path.Operations is null) continue;
            foreach (var operation in path.Operations.Values)
            {
                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
            }
        }

        return Task.CompletedTask;
    }
}
