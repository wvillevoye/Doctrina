using System.Security.Claims;
using Bunit;
using Doctrina.Host.Components.Layout;
using Doctrina.Host.IntegrationTests.Academic;
using Doctrina.Infrastructure.Authentication;
using Doctrina.Infrastructure.Modules;
using Doctrina.Modules.ApiKeys;
using Doctrina.Modules.ApiKeys.Application;
using Doctrina.Modules.ApiKeys.Components.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace Doctrina.Host.IntegrationTests.ApiKeys;

// Spec api-keys, requirement "De key is makkelijk te kopiëren en de pagina te vinden".
public sealed class DeKeyIsMakkelijkTeKopierenEnDePaginaTeVinden(DoctrinaHostFactory factory) : IClassFixture<DoctrinaHostFactory>
{
    private static CancellationToken Ct => Xunit.TestContext.Current.CancellationToken;

    [Fact]
    public async Task KeyKopieren()
    {
        await using var academic = await AcademicHost.CreateAsync(factory, Ct, "ApiKeys");
        await using var context = new BunitContext();
        context.Services.AddSingleton(TimeProvider.System);
        // A new host scope per resolve, as in the app: the page's load and save must not share a DbContext.
        context.Services.AddTransient(_ => academic.Host.Services.CreateScope().ServiceProvider.GetRequiredService<ApiKeyService>());
        var auth = context.AddAuthorization();
        auth.SetAuthorized("Dev Eloper");
        auth.SetClaims(
            new Claim(DoctrinaClaimTypes.Subject, "sub-developer"),
            new Claim(DoctrinaClaimTypes.Permission, "Academic.Read"));
        var clipboard = context.JSInterop.SetupVoid("navigator.clipboard.writeText", _ => true).SetVoidResult();
        var page = context.Render<ApiKeysPage>();

        page.Find("[data-testid=key-form] input").Change("Grades script");
        await page.Find("[data-testid=key-form]").SubmitAsync();
        page.WaitForElement("[data-testid=copy-key]");
        var key = page.Find("[data-testid=new-key]").TextContent;
        await page.Find("[data-testid=copy-key]").ClickAsync(new());

        Assert.Equal(key, Assert.Single(clipboard.Invocations).Arguments[0]);
        Assert.Equal("Copied", page.Find("[data-testid=copy-key]").TextContent.Trim());
        // Directly under the form, so the user sees it where they clicked.
        Assert.True(page.Markup.IndexOf("new-key-alert", StringComparison.Ordinal) > page.Markup.IndexOf("key-form", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(ApiKeysPermissions.Manage, true)]
    [InlineData("Academic.Read", false)]
    public async Task MenuItem(string permission, bool visible)
    {
        await using var context = new BunitContext();
        context.Services.AddSingleton(ModuleCatalog.Create([new ApiKeysModule()], [ApiKeysModule.ModuleName]));
        var auth = context.AddAuthorization();
        auth.SetAuthorized("Dev Eloper");
        auth.SetClaims(new Claim(DoctrinaClaimTypes.Permission, permission));

        var links = context.Render<NavMenu>().FindAll("a").Select(a => a.TextContent.Trim()).ToList();

        Assert.Equal(visible ? ["Home", "My profile", "API keys"] : ["Home", "My profile"], links);
    }
}
