using Doctrina.Core.Authentication;
using Doctrina.Modules.ApiKeys.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Doctrina.Modules.ApiKeys.Application;

/// <summary>Looks up a key by its hash and rejects unknown, expired and revoked keys (spec api-keys).</summary>
public sealed class ApiKeyValidator(ApiKeysDbContext db, TimeProvider time) : IApiKeyValidator
{
    /// <summary><c>LastUsedOn</c> is updated at most this often (design D3).</summary>
    private static readonly TimeSpan LastUsedInterval = TimeSpan.FromHours(1);

    public async Task<ApiKeyIdentity?> ValidateAsync(string key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        var hash = ApiKeyService.Hash(key);
        var stored = await db.ApiKeys.AsNoTracking().SingleOrDefaultAsync(k => k.TokenHash == hash, cancellationToken);
        var now = time.GetUtcNow().UtcDateTime;
        if (stored is null || stored.DateRevoked is not null || stored.ExpiresOn <= now)
        {
            return null;
        }

        if (stored.LastUsedOn is null || now - stored.LastUsedOn >= LastUsedInterval)
        {
            await db.ApiKeys.Where(k => k.Id == stored.Id).ExecuteUpdateAsync(s => s.SetProperty(k => k.LastUsedOn, now), cancellationToken);
        }

        return new ApiKeyIdentity(stored.Id, stored.OwnerSubject, stored.OwnerName, stored.PersonId, stored.Roles, stored.Permissions);
    }
}
