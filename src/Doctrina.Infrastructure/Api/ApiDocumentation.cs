using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace Doctrina.Infrastructure.Api;

/// <summary>
/// OpenAPI document (<c>/openapi/v1.json</c>) and Scalar (<c>/scalar</c>) for the <c>/api/v1</c> endpoints, with the
/// bearer security scheme (design D9). On in Development; elsewhere only if <c>Api:Documentation:Enabled</c> is true.
/// </summary>
public static class ApiDocumentation
{
    public const string EnabledKey = "Api:Documentation:Enabled";
    public const string DocumentName = "v1";
    public const string SchemeName = "Bearer";
    public const string OAuthSchemeName = "OAuth2";
    public const string TokenUrlKey = "Api:Documentation:TokenUrl";
    public const string ClientIdKey = "Api:Documentation:ClientId";
    public const string ClientSecretKey = "Api:Documentation:ClientSecret";

    public static bool IsEnabled(IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);
        return bool.TryParse(configuration[EnabledKey], out var enabled) ? enabled : environment.IsDevelopment();
    }

    public static IServiceCollection AddDoctrinaOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(DocumentName, options =>
        {
            options.ShouldInclude = description => description.RelativePath?.StartsWith("api/v1", StringComparison.OrdinalIgnoreCase) == true;
            options.AddDocumentTransformer((document, context, _) =>
            {
                document.Info.Title = "Doctrina API";
                document.Info.Version = "v1";
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>(StringComparer.Ordinal);
                document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Access token van de identity provider (gebruiker of client credentials) met audience doctrina-api.",
                };

                // Lets Scalar fetch (and refresh) a token itself; only when a token URL is configured.
                if (Uri.TryCreate(context.ApplicationServices.GetService<IConfiguration>()?[TokenUrlKey], UriKind.Absolute, out var tokenUrl))
                {
                    document.Components.SecuritySchemes[OAuthSchemeName] = new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.OAuth2,
                        Description = "Client credentials against the identity provider (audience doctrina-api).",
                        Flows = new OpenApiOAuthFlows
                        {
                            ClientCredentials = new OpenApiOAuthFlow { TokenUrl = tokenUrl, Scopes = new Dictionary<string, string>() },
                        },
                    };
                }

                return Task.CompletedTask;
            });
            options.AddOperationTransformer((operation, context, _) =>
            {
                var anonymous = context.Description.ActionDescriptor.EndpointMetadata
                    .OfType<Microsoft.AspNetCore.Authorization.IAllowAnonymous>().Any();
                if (!anonymous)
                {
                    operation.Security ??= [];
                    operation.Security.Add(new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(SchemeName, context.Document)] = [],
                    });
                    // Operations are transformed before the document is, so ask the configuration, not the document.
                    if (Uri.TryCreate(context.ApplicationServices.GetService<IConfiguration>()?[TokenUrlKey], UriKind.Absolute, out var oauthUrl) && oauthUrl is not null)
                    {
                        operation.Security.Add(new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference(OAuthSchemeName, context.Document)] = [],
                        });
                    }
                }

                return Task.CompletedTask;
            });
        });

    /// <summary>Maps the OpenAPI document and Scalar, if the documentation is enabled.</summary>
    public static IEndpointRouteBuilder MapDoctrinaApiDocumentation(this IEndpointRouteBuilder endpoints, IConfiguration configuration, IHostEnvironment environment)
    {
        if (!IsEnabled(configuration, environment))
        {
            return endpoints;
        }

        endpoints.MapOpenApi().AllowAnonymous();
        endpoints.MapScalarApiReference(options =>
        {
            options.WithTitle("Doctrina API");

            // Prefill the client in Development only: /scalar is anonymous, so a secret there is visible to everyone who can open it.
            if (environment.IsDevelopment() && !string.IsNullOrEmpty(configuration[TokenUrlKey]))
            {
                options.AddPreferredSecuritySchemes(OAuthSchemeName).AddClientCredentialsFlow(OAuthSchemeName, flow =>
                {
                    flow.ClientId = configuration[ClientIdKey];
                    flow.ClientSecret = configuration[ClientSecretKey];
                });
            }
        }).AllowAnonymous();
        return endpoints;
    }
}
