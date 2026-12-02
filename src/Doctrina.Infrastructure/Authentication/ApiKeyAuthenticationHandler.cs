using System.Security.Claims;
using System.Text.Encodings.Web;
using Doctrina.Core.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Doctrina.Infrastructure.Authentication;

/// <summary>
/// Authenticates <c>Authorization: Bearer dck_…</c> through <see cref="IApiKeyValidator"/> (change add-developer-api-keys,
/// design D2). Without a validator (module off) every key is rejected. The key is never logged.
/// </summary>
public sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    /// <summary>The bearer token of <paramref name="authorization"/> if it is an API key, otherwise <see langword="null"/>.</summary>
    public static string? KeyFrom(string? authorization)
    {
        const string bearer = "Bearer ";
        if (authorization is null || !authorization.StartsWith(bearer, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization[bearer.Length..].Trim();
        return token.StartsWith(DoctrinaPolicies.ApiKeyPrefix, StringComparison.Ordinal) ? token : null;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var key = KeyFrom(Request.Headers[HeaderNames.Authorization]);
        if (key is null)
        {
            return AuthenticateResult.NoResult();
        }

        var validator = Context.RequestServices.GetService<IApiKeyValidator>();
        var identity = validator is null ? null : await validator.ValidateAsync(key, Context.RequestAborted);
        if (identity is null)
        {
            return AuthenticateResult.Fail("Invalid, expired or revoked API key.");
        }

        var claims = new List<Claim>
        {
            new(DoctrinaClaimTypes.Subject, identity.Subject),
            new(DoctrinaClaimTypes.ApiKey, identity.KeyId.ToString("D")),
        };
        if (!string.IsNullOrEmpty(identity.Name))
        {
            claims.Add(new Claim(DoctrinaClaimTypes.Name, identity.Name));
        }

        if (!string.IsNullOrEmpty(identity.PersonId))
        {
            claims.Add(new Claim(DoctrinaClaimTypes.PersonId, identity.PersonId));
        }

        claims.AddRange(identity.Roles.Select(r => new Claim(DoctrinaClaimTypes.Roles, r)));
        claims.AddRange(identity.Permissions.Select(p => new Claim(DoctrinaClaimTypes.ApiKeyPermission, p)));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name, DoctrinaClaimTypes.Name, DoctrinaClaimTypes.Roles));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }
}
