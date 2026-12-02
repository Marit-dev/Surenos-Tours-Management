using Microsoft.OpenApi;

namespace SurenosTours.Api.Security;

internal static class SecurityOpenApi
{
    public static IServiceCollection AddSecurityOpenApi(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes["SessionCookie"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = environment.IsDevelopment() ? "SurenosTours.Session" : "__Host-SurenosTours.Session",
                Description = "Cookie HttpOnly emitida por login. No se devuelve un token de sesión en JSON."
            };
            foreach (var path in document.Paths.Where(x => x.Key.StartsWith("/api/", StringComparison.Ordinal)))
            {
                if (path.Value.Operations is not { } operations) continue;
                foreach (var entry in operations)
                {
                    var operation = entry.Value;
                    if (path.Key is not "/api/auth/login" and not "/api/auth/csrf")
                    {
                        operation.Security ??= [];
                        operation.Security.Add(new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference("SessionCookie", document)] = []
                        });
                    }
                    if (entry.Key.ToString().ToUpperInvariant() is "POST" or "PUT" or "PATCH" or "DELETE")
                    {
                        operation.Parameters ??= [];
                        operation.Parameters.Add(new OpenApiParameter
                        {
                            Name = ApiSecurityConfiguration.CsrfHeader, In = ParameterLocation.Header, Required = true,
                            Description = "Token obtenido de GET /api/auth/csrf para la identidad actual, acompañado de su cookie CSRF.",
                            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
                        });
                    }
                }
            }
            return Task.CompletedTask;
        }));
        return services;
    }
}
