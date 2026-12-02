using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Doctrina.Host.IntegrationTests.Academic;
using Doctrina.Host.IntegrationTests.ApiConventions;
using Doctrina.Host.IntegrationTests.HostUi;
using Doctrina.Modules.ApiKeys.Application;
using Doctrina.TestKit.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Doctrina.Host.IntegrationTests.Academic.AcademicHost;

namespace Doctrina.Host.IntegrationTests.ApiKeys;

internal static class Keys
{
    /// <summary>A key of a user who has roles test.read and test.write, limited to <paramref name="permissions"/>.</summary>
    public static async Task<string> CreateAsync(AcademicHost academic, params string[] permissions)
    {
        using var scope = academic.Host.Services.CreateScope();
        var owner = new KeyOwner("sub-developer", "Dev Eloper", "P7000009", ["test.read", "test.write"], ["Academic.Read", "Academic.Write"]);
        var result = await scope.ServiceProvider.GetRequiredService<ApiKeyService>()
            .CreateAsync(owner, "Test key", DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30), permissions, CancellationToken.None);
        Assert.True(result.IsSuccess, result.Error?.ToString());
        return result.Value!.Key;
    }

    public static HttpClient Client(AcademicHost academic, string bearer)
    {
        var client = academic.Host.CreateBrowser();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        return client;
    }

    public static StringContent Course(string id) => new($$"""{"courseId":"{{id}}","name":"Course {{id}}"}""", System.Text.Encoding.UTF8, "application/json");
}

// Spec api-conventions, requirement "De API accepteert persoonlijke API-keys".
public sealed class DeApiAccepteertPersoonlijkeApiKeys(DoctrinaHostFactory factory) : IClassFixture<DoctrinaHostFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task JwtBlijftWerken()
    {
        foreach (object[] modules in new object[][] { [], ["ApiKeys"] })
        {
            await using var academic = await AcademicHost.CreateAsync(factory, Ct, modules);
            using var api = academic.Api(factory);

            using var response = await api.GetAsync(Json.Url("/api/v1/courses"), Ct);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task KeyZonderModule()
    {
        await using var academic = await AcademicHost.CreateAsync(factory, Ct);
        using var client = Keys.Client(academic, "dck_looks-like-a-key-but-the-module-is-off");

        using var response = await client.GetAsync(Json.Url("/api/v1/courses"), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

// Spec api-keys, requirement "Een key werkt namens de maker met beperkte permissies".
public sealed class EenKeyWerktNamensDeMakerMetBeperktePermissies(DoctrinaHostFactory factory) : IClassFixture<DoctrinaHostFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task KeyMetLeesrechten()
    {
        await using var academic = await AcademicHost.CreateAsync(factory, Ct, "ApiKeys");
        using var client = Keys.Client(academic, await Keys.CreateAsync(academic, "Academic.Read"));

        using var read = await client.GetAsync(Json.Url("/api/v1/courses"), Ct);
        using var write = await client.PostAsync(Json.Url("/api/v1/courses"), Keys.Course("C1"), Ct);
        using var me = await client.GetAsync(Json.Url("/api/v1/me"), Ct);

        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
        Assert.Equal("Auth.Forbidden", (await write.ProblemAsync(Ct)).GetProperty("code").GetString());
        Assert.Equal("sub-developer", (await me.ReadAsync(Ct)).GetProperty("subject").GetString());
    }

    [Fact]
    public async Task OnbekendeKey()
    {
        await using var academic = await AcademicHost.CreateAsync(factory, Ct, "ApiKeys");
        using var client = Keys.Client(academic, "dck_onbekend");

        using var response = await client.GetAsync(Json.Url("/api/v1/courses"), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

// Spec academic-api, requirement "Schrijven met een API-key gebruikt een eigen bron".
public sealed class SchrijvenMetEenApiKeyGebruiktEenEigenBron(DoctrinaHostFactory factory) : IClassFixture<DoctrinaHostFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task KeySchrijftMetBronApiKey()
    {
        await using var academic = await AcademicHost.CreateAsync(factory, Ct, "ApiKeys");
        using var client = Keys.Client(academic, await Keys.CreateAsync(academic, "Academic.Read", "Academic.Write"));

        using var response = await client.PostAsync(Json.Url("/api/v1/courses"), Keys.Course("C1"), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("ApiKey", (await response.ReadAsync(Ct)).GetProperty("source").GetString());
    }

    [Fact]
    public async Task KeyWijzigtGeenSisRecords()
    {
        await using var academic = await AcademicHost.CreateAsync(factory, Ct, "ApiKeys");
        await academic.SeedAsync("courses", Record(("courseId", "C1"), ("name", "From the SIS")));
        var id = await academic.QueryAsync(db => db.Courses.Select(c => c.Id).SingleAsync(Ct));
        using var client = Keys.Client(academic, await Keys.CreateAsync(academic, "Academic.Read", "Academic.Write"));

        using var response = await client.PatchJsonAsync($"/api/v1/courses/{id}", new { name = "Changed" }, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Academic.Record.OtherSource", (await response.ProblemAsync(Ct)).GetProperty("code").GetString());
    }
}

// Spec api-keys, requirement "Een gebruiker maakt een API-key aan" (the pages; the service has its own tests).
public sealed class EenGebruikerMaaktEenApiKeyAanPaginas(DoctrinaHostFactory factory) : IClassFixture<DoctrinaHostFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PaginaEnLinkMetPermissie()
    {
        await using var academic = await AcademicHost.CreateAsync(factory, Ct, "ApiKeys");

        var (status, html) = await academic.GetAsync(factory, StubUser.Beheerder, "/profile/api-keys", Ct);
        var (_, profile) = await academic.GetAsync(factory, StubUser.Beheerder, "/profile", Ct);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.NotNull(Html.Parse(html).QuerySelector("[data-testid=key-form]"));
        Assert.Equal("/profile/api-keys", Html.Parse(profile).QuerySelector("[data-testid=api-keys-link]")!.GetAttribute("href"));
    }

    [Fact]
    public async Task GeenPermissie()
    {
        await using var academic = await AcademicHost.CreateAsync(factory, Ct, "ApiKeys");

        var (status, html) = await academic.GetAsync(factory, StubUser.Student, "/profile/api-keys", Ct);
        var (_, profile) = await academic.GetAsync(factory, StubUser.Student, "/profile", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, status);
        Assert.Contains(">Access denied</h1>", html, StringComparison.Ordinal);
        Assert.Null(Html.Parse(profile).QuerySelector("[data-testid=api-keys-link]"));
    }
}
