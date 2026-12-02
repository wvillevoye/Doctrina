using Doctrina.Core.Results;
using Doctrina.Modules.ApiKeys.Application;
using Microsoft.EntityFrameworkCore;

namespace Doctrina.Modules.ApiKeys.Tests;

// Spec api-keys, requirement "Een gebruiker maakt een API-key aan".
public sealed class EenGebruikerMaaktEenApiKeyAan
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task KeyAanmaken()
    {
        await using var db = await ApiKeysDatabase.CreateAsync(Ct);

        var result = await db.Service().CreateAsync(ApiKeysDatabase.Owner(), "Grades script", db.Today.AddDays(ApiKeyService.DefaultDays), null, Ct);

        var key = result.Value!.Key;
        Assert.True(result.IsSuccess, result.Error?.ToString());
        Assert.StartsWith("dck_", key, StringComparison.Ordinal);
        await using var context = db.CreateContext();
        var stored = Assert.Single(await context.ApiKeys.AsNoTracking().ToListAsync(Ct));
        Assert.Equal(ApiKeyService.Hash(key), stored.TokenHash);
        Assert.Equal(key[..8], stored.TokenPrefix);
        Assert.DoesNotContain(key, new[] { stored.Name, stored.TokenPrefix, stored.OwnerSubject, stored.OwnerName ?? "" }, StringComparer.Ordinal);
        Assert.Equal(["Academic.Read", "Academic.Write"], stored.Permissions);
        Assert.Equal("Grades script", Assert.Single(await db.Service().ListAsync("sub-1", Ct)).Name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(366)]
    public async Task OnmogelijkeVervaldatum(int days)
    {
        await using var db = await ApiKeysDatabase.CreateAsync(Ct);

        var result = await db.Service().CreateAsync(ApiKeysDatabase.Owner(), "Script", db.Today.AddDays(days), null, Ct);

        Assert.Equal(ApiKeyService.InvalidCode, result.Error!.Code);
        Assert.Contains("expiresOn", result.Error.Details!.Keys);
        await using var context = db.CreateContext();
        Assert.Empty(await context.ApiKeys.ToListAsync(Ct));
    }

    [Fact]
    public async Task SubsetVanPermissies()
    {
        await using var db = await ApiKeysDatabase.CreateAsync(Ct);
        var owner = ApiKeysDatabase.Owner();

        var subset = await db.Service().CreateAsync(owner, "Read only", db.Today.AddDays(30), ["Academic.Read"], Ct);
        var foreign = await db.Service().CreateAsync(owner, "Too much", db.Today.AddDays(30), ["Groups.Manage"], Ct);
        var manage = await db.Service().CreateAsync(owner, "Self-replicating", db.Today.AddDays(30), ["ApiKeys.Manage"], Ct);

        Assert.True(subset.IsSuccess);
        await using var context = db.CreateContext();
        Assert.Equal(["Academic.Read"], (await context.ApiKeys.AsNoTracking().SingleAsync(k => k.Name == "Read only", Ct)).Permissions);
        Assert.Contains("permissions", foreign.Error!.Details!.Keys);
        Assert.Contains("permissions", manage.Error!.Details!.Keys);
        Assert.Equal(1, await context.ApiKeys.CountAsync(Ct));
    }

    [Fact]
    public async Task GeenNaam()
    {
        await using var db = await ApiKeysDatabase.CreateAsync(Ct);

        var result = await db.Service().CreateAsync(ApiKeysDatabase.Owner(), "  ", db.Today.AddDays(30), null, Ct);

        Assert.Contains("name", result.Error!.Details!.Keys);
    }
}

// Spec api-keys, requirement "Een key kan verlopen of worden ingetrokken".
public sealed class EenKeyKanVerlopenOfWordenIngetrokken
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WerkendeKeyGeeftDeMaker()
    {
        await using var db = await ApiKeysDatabase.CreateAsync(Ct);
        var key = (await db.Service().CreateAsync(ApiKeysDatabase.Owner(), "Script", db.Today.AddDays(30), ["Academic.Read"], Ct)).Value!.Key;

        var identity = await db.Validator().ValidateAsync(key, Ct);

        Assert.Equal(("sub-1", "P7000001"), (identity!.Subject, identity.PersonId));
        Assert.Equal(["Academic.Read"], identity.Permissions);
        Assert.Equal(["employee"], identity.Roles);
    }

    [Fact]
    public async Task IngetrokkenKey()
    {
        await using var db = await ApiKeysDatabase.CreateAsync(Ct);
        var created = (await db.Service().CreateAsync(ApiKeysDatabase.Owner(), "Script", db.Today.AddDays(30), null, Ct)).Value!;
        Assert.NotNull(await db.Validator().ValidateAsync(created.Key, Ct));

        var revoked = await db.Service().RevokeAsync("sub-1", created.Id, Ct);

        Assert.True(revoked.IsSuccess);
        Assert.Null(await db.Validator().ValidateAsync(created.Key, Ct));
        Assert.NotNull(Assert.Single(await db.Service().ListAsync("sub-1", Ct)).DateRevoked);
    }

    [Fact]
    public async Task VerlopenKey()
    {
        await using var db = await ApiKeysDatabase.CreateAsync(Ct);
        var key = (await db.Service().CreateAsync(ApiKeysDatabase.Owner(), "Script", db.Today.AddDays(2), null, Ct)).Value!.Key;

        db.Time.Advance(TimeSpan.FromDays(2)); // still the last day
        var onLastDay = await db.Validator().ValidateAsync(key, Ct);
        db.Time.Advance(TimeSpan.FromDays(1));
        var afterwards = await db.Validator().ValidateAsync(key, Ct);

        Assert.NotNull(onLastDay);
        Assert.Null(afterwards);
    }

    [Fact]
    public async Task OnbekendeKey()
    {
        await using var db = await ApiKeysDatabase.CreateAsync(Ct);

        Assert.Null(await db.Validator().ValidateAsync("dck_onbekend", Ct));
    }

    [Fact]
    public async Task AlleenEigenKeys()
    {
        await using var db = await ApiKeysDatabase.CreateAsync(Ct);
        var mine = (await db.Service().CreateAsync(ApiKeysDatabase.Owner("sub-1"), "Mine", db.Today.AddDays(30), null, Ct)).Value!;
        var theirs = (await db.Service().CreateAsync(ApiKeysDatabase.Owner("sub-2"), "Theirs", db.Today.AddDays(30), null, Ct)).Value!;

        var list = await db.Service().ListAsync("sub-1", Ct);
        var revoke = await db.Service().RevokeAsync("sub-1", theirs.Id, Ct);

        Assert.Equal("Mine", Assert.Single(list).Name);
        Assert.Equal(ApiKeyService.NotFoundCode, revoke.Error!.Code);
        Assert.NotNull(await db.Validator().ValidateAsync(theirs.Key, Ct));
        Assert.NotNull(await db.Validator().ValidateAsync(mine.Key, Ct));
    }

    [Fact]
    public async Task LastUsedHooguitEensPerUur()
    {
        await using var db = await ApiKeysDatabase.CreateAsync(Ct);
        var key = (await db.Service().CreateAsync(ApiKeysDatabase.Owner(), "Script", db.Today.AddDays(30), null, Ct)).Value!.Key;

        await db.Validator().ValidateAsync(key, Ct);
        var first = (await db.Service().ListAsync("sub-1", Ct))[0].LastUsedOn;
        db.Time.Advance(TimeSpan.FromMinutes(30));
        await db.Validator().ValidateAsync(key, Ct);
        var soon = (await db.Service().ListAsync("sub-1", Ct))[0].LastUsedOn;
        db.Time.Advance(TimeSpan.FromMinutes(31));
        await db.Validator().ValidateAsync(key, Ct);
        var later = (await db.Service().ListAsync("sub-1", Ct))[0].LastUsedOn;

        Assert.NotNull(first);
        Assert.Equal(first, soon);
        Assert.True(later > first);
    }
}
