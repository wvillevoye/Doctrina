using Doctrina.Infrastructure.Persistence;
using Doctrina.Modules.ApiKeys.Application;
using Doctrina.Modules.ApiKeys.Infrastructure;
using Doctrina.TestKit.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Doctrina.Modules.ApiKeys.Tests;

/// <summary>
/// An empty LocalDB database with the ApiKeys migrations applied, per test, and a clock the test controls.
/// The base connection string comes from <c>src/Doctrina.Host/appsettings.Test.json</c>.
/// </summary>
internal sealed class ApiKeysDatabase : IAsyncDisposable
{
    private static readonly Lazy<string> BaseConnectionString = new(() =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(RepoRoot(), "src", "Doctrina.Host", "appsettings.Test.json"), optional: false)
            .Build()
            .GetConnectionString(ModuleDatabase.ConnectionStringName)
        ?? throw new InvalidOperationException("ConnectionStrings:Doctrina is missing in appsettings.Test.json."));

    private readonly LocalDbTestDatabase _database;

    private ApiKeysDatabase(LocalDbTestDatabase database) => _database = database;

    /// <summary>2026-12-01 12:00 UTC.</summary>
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));

    public DateOnly Today => DateOnly.FromDateTime(Time.GetUtcNow().UtcDateTime);

    public static async Task<ApiKeysDatabase> CreateAsync(CancellationToken cancellationToken)
    {
        var database = new ApiKeysDatabase(await LocalDbTestDatabase.CreateAsync(BaseConnectionString.Value, cancellationToken));
        await using var context = database.CreateContext();
        await context.Database.MigrateAsync(cancellationToken);
        return database;
    }

    /// <summary>A fresh context (own change tracker), like a new request.</summary>
    public ApiKeysDbContext CreateContext() =>
        new(ModuleDatabase.CreateOptions<ApiKeysDbContext>(_database.ConnectionString, ApiKeysModule.ModuleName));

    public ApiKeyService Service() => new(CreateContext(), Time);

    public ApiKeyValidator Validator() => new(CreateContext(), Time);

    /// <summary>Someone with the given roles and permissions.</summary>
    public static KeyOwner Owner(string subject = "sub-1", params string[] permissions) =>
        new(subject, "Test Owner", "P7000001", ["employee"], permissions.Length == 0 ? ["Academic.Read", "Academic.Write", "ApiKeys.Manage"] : permissions);

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Doctrina.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Doctrina.slnx not found above " + AppContext.BaseDirectory);
    }
}
