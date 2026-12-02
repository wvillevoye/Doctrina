using Doctrina.Core.Authentication;
using Doctrina.Core.Modules;
using Doctrina.Infrastructure.Api;
using Doctrina.Infrastructure.Persistence;
using Doctrina.Modules.ApiKeys.Application;
using Doctrina.Modules.ApiKeys.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Doctrina.Modules.ApiKeys;

/// <summary>The ApiKeys module: personal developer API keys (change add-developer-api-keys).</summary>
public sealed class ApiKeysModule : IModule
{
    public const string ModuleName = "ApiKeys";

    public string Name => ModuleName;

    public IReadOnlyCollection<string> DependsOn => [];

    public IReadOnlyCollection<Permission> Permissions =>
    [
        new(ApiKeysPermissions.Manage, "Create and revoke your own personal API keys"),
    ];

    // Order >= 1000: the host places these items under "My profile" (NavMenu).
    public IReadOnlyCollection<NavItem> Navigation =>
    [
        new("API keys", "/profile/api-keys", ApiKeysPermissions.Manage, Order: 1000, Icon: "code"),
    ];

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<ApiKeysDbContext>(configuration, Name);
        services.AddErrorTitles("Doctrina.Modules.ApiKeys.Resources.ApiKeysErrors", typeof(ApiKeysModule).Assembly);
        services.AddScoped<ApiKeyService>();
        services.AddScoped<IApiKeyValidator, ApiKeyValidator>();
        services.AddHealthChecks().AddCheck<ApiKeysHealthCheck>("apikeys", tags: [ModuleHealthChecks.TagFor(Name)]);
    }

    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        // No API endpoints: keys are managed on /profile/api-keys, and a key can't manage keys.
    }
}

/// <summary>Permissions of the ApiKeys module.</summary>
public static class ApiKeysPermissions
{
    public const string Manage = "ApiKeys.Manage";

    /// <summary>Permissions that never go on a key, so a key can't create keys.</summary>
    public const string Prefix = "ApiKeys.";
}
