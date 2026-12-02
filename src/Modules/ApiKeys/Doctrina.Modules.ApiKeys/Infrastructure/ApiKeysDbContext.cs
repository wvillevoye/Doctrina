using Doctrina.Infrastructure.Persistence;
using Doctrina.Modules.ApiKeys.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Doctrina.Modules.ApiKeys.Infrastructure;

/// <summary>Database context of the ApiKeys module (schema <c>apikeys</c>).</summary>
public sealed class ApiKeysDbContext(DbContextOptions<ApiKeysDbContext> options) : ModuleDbContext(options)
{
    public const int NameMaxLength = 100;

    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.Entity<ApiKey>(b =>
        {
            b.Property(k => k.Name).HasMaxLength(NameMaxLength);
            b.Property(k => k.OwnerSubject).HasMaxLength(256);
            b.Property(k => k.OwnerName).HasMaxLength(256);
            b.Property(k => k.PersonId).HasMaxLength(64);
            b.Property(k => k.TokenHash).HasMaxLength(32).IsFixedLength();
            b.Property(k => k.TokenPrefix).HasMaxLength(16);
            b.HasIndex(k => k.TokenHash).IsUnique();
            b.HasIndex(k => k.OwnerSubject);
        });
        base.OnModelCreating(modelBuilder);
    }
}

/// <summary>Design-time factory for <c>dotnet ef</c>.</summary>
public sealed class ApiKeysDbContextFactory() : ModuleDesignTimeDbContextFactory<ApiKeysDbContext>(ApiKeysModule.ModuleName);

/// <summary>Healthy when the module's database can be reached.</summary>
internal sealed class ApiKeysHealthCheck(ApiKeysDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("The ApiKeys database can't be reached.");
}
