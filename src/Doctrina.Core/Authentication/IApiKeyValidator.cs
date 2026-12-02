namespace Doctrina.Core.Authentication;

/// <summary>
/// Validates a personal API key (<c>dck_…</c>). Implemented by the ApiKeys module; the authentication handler in
/// <c>Doctrina.Infrastructure</c> calls it when the module is enabled (change add-developer-api-keys, design D1).
/// </summary>
public interface IApiKeyValidator
{
    /// <summary>The owner and rights of <paramref name="key"/>, or <see langword="null"/> if it is unknown, expired or revoked.</summary>
    Task<ApiKeyIdentity?> ValidateAsync(string key, CancellationToken cancellationToken);
}

/// <summary>Who an API key acts as: its owner at creation time, and the permissions the key is limited to.</summary>
/// <param name="KeyId">Id of the key.</param>
/// <param name="Subject">The owner's <c>sub</c>.</param>
/// <param name="Name">The owner's display name.</param>
/// <param name="PersonId">The owner's person number, if any.</param>
/// <param name="Roles">The owner's roles when the key was created.</param>
/// <param name="Permissions">The permissions the key is limited to.</param>
public sealed record ApiKeyIdentity(
    Guid KeyId,
    string Subject,
    string? Name,
    string? PersonId,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions);
