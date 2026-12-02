using Doctrina.Core.Entities;

namespace Doctrina.Modules.ApiKeys.Domain;

/// <summary>
/// A personal developer API key (design D3 of add-developer-api-keys). Only a SHA-256 hash of the key is stored. Not an
/// exchangeable entity: it is never sent to other systems, so it has no <c>ExternalId</c> or <c>Source</c>.
/// </summary>
public sealed class ApiKey : Entity
{
    /// <summary>What the key is for (at most <see cref="Infrastructure.ApiKeysDbContext.NameMaxLength"/> characters).</summary>
    public required string Name { get; set; }

    /// <summary><c>sub</c> of the owner.</summary>
    public required string OwnerSubject { get; set; }

    public string? OwnerName { get; set; }

    public string? PersonId { get; set; }

    /// <summary>The owner's roles when the key was created (design D4).</summary>
    public List<string> Roles { get; set; } = [];

    /// <summary>The permissions the key is limited to.</summary>
    public List<string> Permissions { get; set; } = [];

    /// <summary>SHA-256 of the whole key.</summary>
    public required byte[] TokenHash { get; set; }

    /// <summary>First characters of the key, to recognise it in the list.</summary>
    public required string TokenPrefix { get; set; }

    public DateTime DateCreated { get; set; }

    /// <summary>The key stops working at this moment (UTC, exclusive): midnight after the chosen date.</summary>
    public DateTime ExpiresOn { get; set; }

    public DateTime? DateRevoked { get; set; }

    /// <summary>Updated at most once per hour.</summary>
    public DateTime? LastUsedOn { get; set; }
}
