using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Doctrina.Core.Results;
using Doctrina.Infrastructure.Authentication;
using Doctrina.Modules.ApiKeys.Domain;
using Doctrina.Modules.ApiKeys.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Doctrina.Modules.ApiKeys.Application;

/// <summary>The person who creates a key: what the key may act as.</summary>
/// <param name="Subject"><c>sub</c> of the owner.</param>
/// <param name="Name">Display name.</param>
/// <param name="PersonId">Person number, if any.</param>
/// <param name="Roles">The owner's roles.</param>
/// <param name="Permissions">The owner's permissions.</param>
public sealed record KeyOwner(string Subject, string? Name, string? PersonId, IReadOnlyCollection<string> Roles, IReadOnlyCollection<string> Permissions);

/// <summary>A new key. <see cref="Key"/> is shown once and never stored.</summary>
public sealed record CreatedKey(Guid Id, string Key);

/// <summary>Creates, lists and revokes the personal API keys of one owner (spec api-keys).</summary>
public sealed class ApiKeyService(ApiKeysDbContext db, TimeProvider time)
{
    public const int DefaultDays = 90;
    public const int MaxDays = 365;
    public const string InvalidCode = "ApiKeys.Key.Invalid";
    public const string NotFoundCode = "ApiKeys.Key.NotFound";

    /// <summary>SHA-256 of a key; enough for a key with 256 bits of entropy (design D3).</summary>
    public static byte[] Hash(string key) => SHA256.HashData(Encoding.UTF8.GetBytes(key));

    /// <summary>
    /// Creates a key that is valid through <paramref name="expiresOn"/>. <paramref name="permissions"/> = <see langword="null"/>
    /// means all permissions of the owner except <c>ApiKeys.*</c>; otherwise it must be a subset of those.
    /// </summary>
    public async Task<Result<CreatedKey>> CreateAsync(
        KeyOwner owner, string? name, DateOnly expiresOn, IReadOnlyCollection<string>? permissions, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(owner);
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > ApiKeysDbContext.NameMaxLength)
        {
            errors["name"] = [$"Enter a name of at most {ApiKeysDbContext.NameMaxLength} characters."];
        }

        var now = time.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        if (expiresOn <= today || expiresOn > today.AddDays(MaxDays))
        {
            errors["expiresOn"] = [$"Choose a date after today and at most {MaxDays} days from now."];
        }

        var allowed = owner.Permissions.Where(p => !p.StartsWith(ApiKeysPermissions.Prefix, StringComparison.Ordinal)).Distinct().Order(StringComparer.Ordinal).ToList();
        var chosen = permissions is null ? allowed : [.. permissions.Distinct().Order(StringComparer.Ordinal)];
        if (chosen.Except(allowed).Any())
        {
            errors["permissions"] = ["You can only give a key permissions that you have yourself."];
        }

        if (errors.Count > 0)
        {
            return Error.Validation(InvalidCode, "The API key is invalid.", errors);
        }

        var key = DoctrinaKey();
        var entity = new ApiKey
        {
            Name = name!,
            OwnerSubject = owner.Subject,
            OwnerName = owner.Name,
            PersonId = owner.PersonId,
            Roles = [.. owner.Roles.Distinct()],
            Permissions = chosen,
            TokenHash = Hash(key),
            TokenPrefix = key[..8],
            DateCreated = now,
            ExpiresOn = expiresOn.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
        };
        db.ApiKeys.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return new CreatedKey(entity.Id, key);
    }

    /// <summary>The keys of <paramref name="subject"/>, newest first. Never someone else's.</summary>
    public async Task<IReadOnlyList<ApiKey>> ListAsync(string subject, CancellationToken cancellationToken) =>
        await db.ApiKeys.AsNoTracking().Where(k => k.OwnerSubject == subject).OrderByDescending(k => k.DateCreated).ToListAsync(cancellationToken);

    /// <summary>Revokes a key of <paramref name="subject"/>; someone else's key is "not found".</summary>
    public async Task<Result> RevokeAsync(string subject, Guid id, CancellationToken cancellationToken)
    {
        var key = await db.ApiKeys.SingleOrDefaultAsync(k => k.Id == id && k.OwnerSubject == subject, cancellationToken);
        if (key is null)
        {
            return Error.NotFound(NotFoundCode, "API key not found.");
        }

        key.DateRevoked ??= time.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <summary><c>dck_</c> plus 43 characters (32 random bytes, base64url).</summary>
    private static string DoctrinaKey() => DoctrinaPolicies.ApiKeyPrefix + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
}
