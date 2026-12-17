using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>Finding whose modules to work with, and opening or creating a drawing of one (EX-11).</summary>
[TestClass]
public sealed class RegistryModulesPageTests
{
    private static readonly RegistryModuleOwner Stefan = new("Person", 1, "Stefan, Uppsala, Sweden");
    private static readonly RegistryModuleOwner Anna = new("Person", 2, "Anna Berg, Gävle, Sweden");
    private static readonly RegistryModuleOwner Club = new("Group", 3, "Module Club");
    private static readonly RegistryModuleOwner Found = new("Person", 9, "Bernd Berg, Kassel, Germany");

    private static string Drawing(int registryId, int revision)
    {
        var module = new ModuleTemplate { Kind = ModuleTemplateKind.Straight, Name = "Tellby", Standard = TestCatalogue.Instance.FindStandard(TestCatalogue.FremoH0)!, EndProfile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack), Straight = 1000 }
            .Create(TestCatalogue.Instance).Module!.With(m => { m.Revision = revision; m.ExternalReferences = ExternalReferences.WithModuleRegistryId(null, ExternalReferences.ModuleId, registryId); });
        return DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, TestCatalogue.Instance.FindEndProfile));
    }

    private static AppTestContext Context()
    {
        var context = new AppTestContext();
        context.UseApiKey();
        context.Registry.Answers["GET modules/owners"] = () => (HttpStatusCode.OK, context.Registry.Requested[^1].Query.Contains("query=", StringComparison.Ordinal)
            ? """[{"kind":"Person","id":1,"name":"Stefan, Uppsala, Sweden"},{"kind":"Person","id":9,"name":"Bernd Berg, Kassel, Germany"}]"""
            : """[{"kind":"Person","id":1,"name":"Stefan, Uppsala, Sweden"},{"kind":"Person","id":2,"name":"Anna Berg, Gävle, Sweden"},{"kind":"Group","id":3,"name":"Module Club"}]""");
        context.Registry.Answers["GET modules"] = () => (HttpStatusCode.OK, context.Registry.Requested[^1].Query.Contains("personId=1", StringComparison.Ordinal)
            ? """[{"id":12,"name":"Tellby","scale":"H0","hasDrawing":true},{"id":13,"name":"Curve","configurationLabel":"Short","scale":"H0","hasDrawing":false}]"""
            : """[{"id":30,"name":"Other","scale":"H0","hasDrawing":false}]""");
        context.Registry.Answers["GET modules/12/drawing"] = () => (HttpStatusCode.OK, Drawing(12, revision: 4));
        return context;
    }

    private static string[] Shown(IRenderedComponent<RegistryModulesPage> page) => [.. page.FindAll("#owner-matches button").Select(b => b.TextContent)];

    [TestMethod]
    public void TheUsersOwnModulesAreShownFirst()
    {
        using var context = Context();
        var page = context.Render<RegistryModulesPage>();

        page.WaitForAssertion(() => Assert.HasCount(2, page.FindAll("#registry-modules li")));
        Assert.AreEqual(Stefan.Name, page.Find("#owner-search").GetAttribute("value"));
        Assert.Contains("Curve Short", page.Find("#registry-modules").TextContent);
        Assert.IsEmpty(page.FindAll("#owner-matches"), "the list opens when searching");
    }

    [TestMethod]
    public void TypingNarrowsTheListAndAsksTheRegistryAfterAPause()
    {
        using var context = Context();
        var page = context.Render<RegistryModulesPage>();
        page.WaitForElement("#registry-modules");
        var before = context.Registry.Requests.Count;

        page.Find("#owner-search").Input("be");
        CollectionAssert.AreEqual(new[] { Anna.Name }, Shown(page));
        page.Find("#owner-search").Input("ber");
        page.Find("#owner-search").Input("berg");
        Assert.HasCount(before, context.Registry.Requests, "not for every letter");
        context.Time.Advance(OwnerSearch.Pause);

        page.WaitForAssertion(() => CollectionAssert.AreEqual(new[] { Anna.Name, Found.Name }, Shown(page)));
        Assert.HasCount(before + 1, context.Registry.Requests);
        Assert.Contains("query=berg", context.Registry.Requested[^1].Query);
        page.FindAll("#owner-matches button")[1].Click();
        page.WaitForAssertion(() => Assert.Contains("Other", page.Find("#registry-modules").TextContent));
        Assert.Contains("personId=9", context.Registry.Requested[^1].Query);
    }

    [TestMethod]
    public void MatchesHaveEveryWordOrWereFoundByTheRegistry()
    {
        RegistryModuleOwner[] own = [Stefan, Anna, Club];
        CollectionAssert.AreEqual(own, OwnerMatches.Of(own, " ").ToArray());
        CollectionAssert.AreEqual(new[] { Anna }, OwnerMatches.Of(own, "GÄVLE anna").ToArray());
        CollectionAssert.AreEqual(new[] { Anna, Found }, OwnerMatches.Of(own, "berg", [Stefan, Anna, Found]).ToArray(), "the user, whom the Registry always gives, doesn't match");
    }

    [TestMethod]
    public void TheOwnerChosenIsChosenAgainNextTime()
    {
        using var context = Context();
        var page = context.Render<RegistryModulesPage>();
        page.WaitForElement("#registry-modules");
        page.Find("#owner-search").Input("anna");
        page.Find("#owner-matches button").Click();
        page.WaitForAssertion(() => Assert.Contains("Other", page.Find("#registry-modules").TextContent));
        page.Dispose();

        var again = context.Render<RegistryModulesPage>();

        again.WaitForAssertion(() => Assert.Contains("Other", again.Find("#registry-modules").TextContent));
        Assert.AreEqual(Anna.Name, again.Find("#owner-search").GetAttribute("value"));
        Assert.HasCount(1, context.Registry.Requested.Where(r => r.Query.Contains("personId=1", StringComparison.Ordinal)), "the user's own modules aren't fetched again");
    }

    [TestMethod]
    public void TheModulesFetchedLastTimeAreShownWhenTheRegistryCantBeReached()
    {
        using var context = Context();
        context.Render<RegistryModulesPage>().WaitForElement("#open-12");
        var owners = context.Registry.Requested.Count(r => r.AbsolutePath.EndsWith("modules/owners", StringComparison.Ordinal));
        context.Registry.Answers["GET modules"] = () => (HttpStatusCode.InternalServerError, "");

        var again = context.Render<RegistryModulesPage>();

        again.WaitForElement("[role=alert]");
        Assert.HasCount(2, again.FindAll("#registry-modules li"));
        Assert.HasCount(owners, context.Registry.Requested.Where(r => r.AbsolutePath.EndsWith("modules/owners", StringComparison.Ordinal)), "the owners are kept while the app runs");
    }

    [TestMethod]
    public void WhatIsRememberedBelongsToTheApiKeyItWasFetchedWith()
    {
        var memory = RegistryModuleMemory.For("key-1").WithOwner(Anna).WithModules(Anna, "H0", [new(30, "Other", HasDrawing: false)]);

        Assert.IsTrue(memory.IsFor(" key-1 "));
        Assert.IsFalse(memory.IsFor("key-2"));
        Assert.DoesNotContain("key-1", memory.KeyFingerprint);
        Assert.IsNull(memory.ModulesOf(Anna, null), "another scale");
        Assert.IsTrue(memory.WithDrawingOf(30).ModulesOf(Anna, "h0")!.Single().HasDrawing);
    }

    [TestMethod]
    public void OnlyTheMostRecentOwnersAreRemembered()
    {
        var memory = RegistryModuleMemory.For("key");
        for (var id = 1; id <= RegistryModuleMemory.MaxOwners + 1; id++) memory = memory.WithModules(new("Person", id, $"P{id}"), null, []);
        memory = memory.WithModules(new("Person", 5, "P5"), null, [new(1, "M", HasDrawing: true)]);

        Assert.HasCount(RegistryModuleMemory.MaxOwners, memory.Modules);
        Assert.AreEqual(5, memory.Modules[0].OwnerId);
        Assert.IsNull(memory.ModulesOf(new("Person", 1, "P1"), null), "the oldest is forgotten");
    }

    [TestMethod]
    public void ADrawingIsOpenedFromTheRegistry()
    {
        using var context = Context();
        var page = context.Render<RegistryModulesPage>();

        page.WaitForElement("#open-12").Click();

        page.WaitForAssertion(() => Assert.HasCount(1, context.Workbench.Drafts));
        var draft = context.Workbench.Drafts.Values.Single();
        Assert.AreEqual((4, false), (draft.Revision, draft.HasUnsavedChanges));
        page.WaitForAssertion(() => Assert.EndsWith($"drawing/{draft.Id}", context.Services.GetRequiredService<NavigationManager>().Uri));
    }

    [TestMethod]
    public async Task UnsavedChangesAreContinuedRatherThanReplaced()
    {
        await using var context = Context();
        var drawings = context.Services.GetRequiredService<RegistryDrawingService>();
        var module = new RegistryChoice(12, "Tellby", HasDrawing: true);
        var draft = (await drawings.OpenModuleAsync(module))!;
        context.Workbench.Drafts[draft.Id] = draft with { HasUnsavedChanges = true, Name = "Mine" };

        Assert.AreEqual("Mine", (await drawings.OpenModuleAsync(module))!.Name);
    }

    [TestMethod]
    public void AMissingDrawingIsCreatedForTheRegisteredModule()
    {
        using var context = Context();
        var page = context.Render<RegistryModulesPage>();
        var address = page.WaitForElement("#draw-13").GetAttribute("href")!;
        context.Services.GetRequiredService<NavigationManager>().NavigateTo(address);

        var form = context.Render<NewModulePage>();
        form.WaitForAssertion(() => Assert.Contains("Curve Short", form.Find("#drawing-for").TextContent));
        form.Find("form").Submit();
        form.WaitForAssertion(() => Assert.HasCount(1, context.Workbench.Drafts), TimeSpan.FromSeconds(5));

        var made = DrawingFileSerializer.DeserializeModule(context.Workbench.Drafts.Values.Single().Json).Module;
        Assert.AreEqual(("Curve", "Short", (int?)13), (made.Name, made.ConfigurationLabel, made.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId)));
    }

    [TestMethod]
    public void ANewerDrawingInTheRegistryIsReplacedOnlyWhenTheUserSaysSo()
    {
        using var context = Context();
        var page = context.Render<RegistryModulesPage>();
        page.WaitForElement("#open-12").Click();
        page.WaitForAssertion(() => Assert.HasCount(1, context.Workbench.Drafts));
        // Someone else saves revision 8 meanwhile.
        context.Registry.Answers["GET modules/12/drawing"] = () => (HttpStatusCode.OK, Drawing(12, revision: 8));
        context.Registry.Answers["POST modules/12/drawing"] = () =>
            DrawingFileSerializer.DeserializeModule(context.Registry.Requests[^1].Body!).Module.Revision > 8 ? (HttpStatusCode.OK, "{}") : (HttpStatusCode.Conflict, """{"title":"older"}""");
        var confirm = context.JSInterop.Setup<bool>("confirm", _ => true);
        confirm.SetResult(false);
        var id = context.Workbench.Drafts.Keys.Single();
        var editor = context.Render<DrawingPage>(p => p.Add(d => d.Id, id));

        editor.WaitForElement("#upload-to-registry").Click();
        editor.WaitForAssertion(() => Assert.Contains("revision 8", (string)confirm.Invocations.Single().Arguments[0]!));
        Assert.AreEqual(4, context.Workbench.Drafts[id].Revision, "declined");

        confirm.SetResult(true);
        editor.WaitForAssertion(() => Assert.IsFalse(editor.Find("#upload-to-registry").HasAttribute("disabled")));
        editor.Find("#upload-to-registry").Click();
        editor.WaitForAssertion(() => Assert.AreEqual(9, context.Workbench.Drafts[id].Revision));
    }

    [TestMethod]
    public void WithoutAValidKeyNothingIsShownOrAsked()
    {
        using var context = new AppTestContext();
        var page = context.Render<RegistryModulesPage>();

        page.WaitForElement("#api-key-needed");
        Assert.IsEmpty(page.FindAll("#owner-search"));
        Assert.IsEmpty(context.Registry.Requests);
        Assert.IsEmpty(context.Render<Home>().FindAll("#registry-modules-link"));
    }
}
