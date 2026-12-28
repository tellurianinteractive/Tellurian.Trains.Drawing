using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Drawing.App.Storage;
using Tellurian.Trains.Drawing.App.Tests.Fakes;
using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>A layout drawing from its creation to a corrected module in it (HP-1, HP-2, HP-16), through the pages.</summary>
[TestClass]
public sealed class LayoutDrawingTests
{
    private const int MeetingLayoutId = 77;
    private const int CurveId = 11;
    private const int TellbyId = 12;

    private static ModuleStandard Standard => TestCatalogue.Instance.FindStandard(TestCatalogue.FremoH0)!;

    private static ModuleFileContent Curve(int? registryId = null, string name = "Curve") =>
        ModuleFileContent.Create(
            new ModuleTemplate { Kind = ModuleTemplateKind.Curve, Name = name, Standard = Standard, EndProfile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack), Radius = 2000, Angle = 30 }
                .Create(TestCatalogue.Instance).Module!.With(m => m.ExternalReferences = registryId is int id ? ExternalReferences.WithModuleRegistryId(null, ExternalReferences.ModuleId, id) : null),
            TestCatalogue.Instance.FindEndProfile);

    /// <summary>A station that the Registry has no drawing of.</summary>
    private static ModuleFileContent Tellby() => new()
    {
        Module = new()
        {
            Name = "Tellby",
            Standard = Standard,
            ModuleOwners = "Stefan",
            Revision = 0,
            ExternalReferences = ExternalReferences.WithModuleRegistryId(null, ExternalReferences.ModuleId, TellbyId),
            OperationLocation = new Station { Name = "Tellby", Signature = "Tby", Tracks = [new(1, "1"), new(2, "2")] },
        },
    };

    /// <summary>A Registry that keeps the modules of one meeting layout, and writes the owners into an uploaded drawing as the real one does.</summary>
    private sealed class MeetingRegistry
    {
        private readonly Dictionary<int, ModuleFileContent> _modules;

        public MeetingRegistry(AppTestContext context, params ModuleFileContent[] modules)
        {
            context.UseApiKey();
            _modules = modules.ToDictionary(IdOf);
            context.Registry.Answers["GET layouts"] = () => (HttpStatusCode.OK, $"[{Layout}]");
            context.Registry.Answers[$"GET layouts/{MeetingLayoutId}/modules"] = () => CanRead
                ? (HttpStatusCode.OK, $$"""{"layout":{{Layout}},"modules":[{{string.Join(',', _modules.Select(m => $$"""{"moduleId":{{m.Key}},"hasDrawing":true,"file":{{DrawingFileSerializer.Serialize(m.Value)}},"regions":[],"responsiblePerson":{{(ResponsiblePerson is null ? "null" : $"\"{ResponsiblePerson}\"")}}}"""))}}]}""")
                : (HttpStatusCode.InternalServerError, "");
            foreach (var id in _modules.Keys)
                context.Registry.Answers[$"POST modules/{id}/drawing"] = () =>
                {
                    if (UploadStatus != HttpStatusCode.OK) return (UploadStatus, """{"title":"Not authorised","key":"NotAuthorized"}""");
                    var uploaded = DrawingFileSerializer.DeserializeModule(context.Registry.Requests[^1].Body!);
                    uploaded.Module.ModuleOwners = "Owner from the Registry";
                    _modules[id] = uploaded;
                    return (HttpStatusCode.OK, "{}");
                };
        }

        public bool CanRead { get; set; } = true;

        /// <summary>The participant all modules are registered on; null as from a Registry that doesn't tell.</summary>
        public string? ResponsiblePerson { get; set; }
        public HttpStatusCode UploadStatus { get; set; } = HttpStatusCode.OK;
        public ModuleFileContent this[int id] { get => _modules[id]; set => _modules[id] = value; }

        private static int IdOf(ModuleFileContent file) => file.Module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId)!.Value;

        private string Layout => $$"""{"id":{{MeetingLayoutId}},"meetingId":5,"meetingName":"Autumn meeting","city":"Tellby","startDate":"2026-12-28","endDate":"2026-12-30","standard":"FREMO/H0-RE","scale":"H0","isOpenForRegistration":true,"numberOfModules":{{_modules.Count}},"numberOfDrawings":1}""";
    }

    private static (Guid Id, LayoutDrawing Plan) WithPlan(AppTestContext context)
    {
        var layout = new LayoutDrawingContent { PreferredStandard = Standard };
        layout.Include(Standard);
        var plan = new LayoutDrawing { Id = Guid.NewGuid(), Name = "Autumn", Locality = LocalityDrawing.Rectangle("Club hall", 10000, 6000), Layout = layout };
        context.Workbench.Drafts[plan.Id] = new() { Id = plan.Id, Kind = DrawingFileKind.Layout, Name = plan.Name, Json = DrawingFileSerializer.Serialize(plan), Modified = context.Time.GetUtcNow() };
        return (plan.Id, plan);
    }

    private static LayoutDrawing Saved(AppTestContext context, Guid id) => DrawingFileSerializer.DeserializeLayoutDrawing(context.Workbench.Drafts[id].Json);

    private static IRenderedComponent<DrawingPage> Open(AppTestContext context, Guid id) => context.Render<DrawingPage>(p => p.Add(d => d.Id, id));

    private static string Address(AppTestContext context) => context.Services.GetRequiredService<NavigationManager>().ToBaseRelativePath(context.Services.GetRequiredService<NavigationManager>().Uri);

    private static void Autosave(AppTestContext context, IRenderedComponent<DrawingPage> page)
    {
        context.Time.Advance(TimeSpan.FromMinutes(1));
        page.WaitForAssertion(() => Assert.AreEqual("Saved in this browser", page.Find("#autosave").GetAttribute("title")));
    }

    private static void Select(IRenderedComponent<DrawingPage> page, string title)
    {
        page.FindAll(".layout-modules button").Single(b => b.TextContent == title).Click();
        page.WaitForAssertion(() => Assert.AreEqual(title, page.Find("#selected-module").TextContent));
    }

    /// <summary>The draft of the module editor that the page went to.</summary>
    private static Draft ModuleDraft(AppTestContext context) => context.Workbench.Drafts[Guid.Parse(Address(context)["drawing/".Length..])];

    /// <summary>Changes the module's draft as its editor does when it autosaves.</summary>
    private static async Task EditAsync(AppTestContext context, Guid id, Action<Module> change)
    {
        var file = DrawingFileSerializer.DeserializeModule(context.Workbench.Drafts[id].Json);
        await context.Services.GetRequiredService<Tellurian.Trains.Drawing.App.Documents.DrawingDocuments>().UpdateAsync(id, DrawingFileSerializer.Serialize(file with { Module = file.Module.With(change) }));
    }

    [TestMethod]
    public void ALayoutDrawingIsMadeFromALocalityDrawing()
    {
        using var context = new AppTestContext();
        var (localityId, json) = TestDrawings.LocalityDrawing("Folkets hus");
        context.Files.FilesToOpen = [new("Folkets hus.locality.json", json)];
        var page = context.Render<NewLayoutDrawingPage>();

        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.HasCount(2, page.FindAll(".error li"), "a name and a locality are needed"));
        page.Find("#layout-name").Change("Autumn meeting");
        page.Find("#open-locality").Click();
        page.Find("#layout-standard").Change(Standard.Id.ToString());
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.HasCount(1, context.Workbench.Drafts));

        var plan = Saved(context, context.Workbench.Drafts.Keys.Single());
        Assert.AreEqual("Autumn meeting", plan.Name);
        Assert.AreEqual(localityId, plan.Locality.Id);
        Assert.AreEqual(Standard.Id, plan.PrimaryStandard!.Id);
        Assert.AreEqual($"drawing/{plan.Id}", Address(context));
    }

    [TestMethod]
    public void ALocalityBeingDrawnCanBeChosen()
    {
        using var context = new AppTestContext();
        var (id, json) = TestDrawings.LocalityDrawing("Folkets hus");
        context.Workbench.Drafts[id] = new() { Id = id, Kind = DrawingFileKind.Locality, Name = "Folkets hus", Json = json, Modified = context.Time.GetUtcNow() };
        var page = context.Render<NewLayoutDrawingPage>();

        var option = page.FindAll("#layout-locality option").Single(o => o.TextContent == "Folkets hus (draft)");
        page.Find("#layout-locality").Change(option.GetAttribute("value")!);

        page.WaitForAssertion(() => Assert.AreEqual("Folkets hus", page.FindAll("#layout-locality option")[0].TextContent));
    }

    [TestMethod]
    public async Task AModuleFromAFileIsChangedInTheLayoutDrawingOnly()
    {
        await using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        context.Files.FilesToOpen = [new("Curve.module.json", DrawingFileSerializer.Serialize(Curve()))];
        var page = Open(context, id);

        page.Find("#add-files").Click();
        page.WaitForAssertion(() => Assert.AreEqual("1 modules added, 0 updated.", page.Find("#layout-status").TextContent));
        Select(page, "Curve");
        Assert.AreEqual("a file", page.Find("#module-source").TextContent);
        page.Find("#edit-module").Click();
        page.WaitForAssertion(() => Assert.HasCount(2, context.Workbench.Drafts));
        var draft = ModuleDraft(context);
        Assert.IsFalse(draft.Layout!.HasChanges);
        await EditAsync(context, draft.Id, m => m.Name = "Curve 30");
        Assert.IsTrue(context.Workbench.Drafts[draft.Id].Layout!.HasChanges);

        var editor = Open(context, draft.Id);
        Assert.Contains("layout drawing Autumn", editor.Find("#layout-link").TextContent);
        editor.Find("#save-to-layout").Click();
        editor.WaitForAssertion(() => Assert.AreEqual($"drawing/{id}?updated=1", Address(context)));

        Assert.AreEqual("Curve 30", Saved(context, id).Layout.Modules.Single().Module.Name);
        Assert.IsFalse(context.Workbench.Drafts[draft.Id].Layout!.HasChanges);
        Assert.IsTrue(context.Workbench.Drafts[draft.Id].HasUnsavedChanges, "the module's own file doesn't have the change");
        Assert.IsEmpty(context.Registry.Requests);
    }

    [TestMethod]
    public void ModulesAreDownloadedFromAMeeting()
    {
        using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        _ = new MeetingRegistry(context, Curve(CurveId), Tellby());
        var page = Open(context, id);

        Download(page);
        Autosave(context, page);

        var layout = Saved(context, id).Layout;
        Assert.HasCount(2, layout.Modules);
        Assert.IsTrue(layout.Modules.All(m => m.IsFromRegistry && m.RegistryLayoutId == MeetingLayoutId));
        Assert.AreEqual("2 modules, 1 without a drawing", page.Find("#module-count").TextContent);
        Assert.Contains("scale=H0", context.Registry.Requested[0].Query);
        Assert.IsTrue(context.Registry.Requests.All(r => r.ApiKey == "secret-key"));
    }

    private static void Download(IRenderedComponent<DrawingPage> page)
    {
        page.Find("#show-meetings").Click();
        page.WaitForAssertion(() => Assert.Contains("Autumn meeting, Tellby", page.Find("#meeting").TextContent));
        page.Find("#download-modules").Click();
        page.WaitForAssertion(() => Assert.Contains("modules added", page.Find("#layout-status").TextContent));
    }

    [TestMethod]
    public void WithoutAnApiKeyFilesCanStillBeAdded()
    {
        using var context = new AppTestContext();
        var (id, _) = WithPlan(context);

        var page = Open(context, id);

        Assert.IsEmpty(page.FindAll("#show-meetings, #refresh-modules, #api-key-needed"));
        Assert.IsFalse(page.Find("#add-files").HasAttribute("disabled"));
    }

    [TestMethod]
    public async Task WithoutAValidKeyAModuleFromTheRegistryIsChangedAsOneFromAFile()
    {
        await using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        _ = new MeetingRegistry(context, Curve(CurveId));
        var draft = await EditCurveAsync(context, id);
        await context.Services.GetRequiredService<Tellurian.Trains.Drawing.App.Settings.SettingsService>().SaveAsync(new());
        var requests = context.Registry.Requests.Count;

        var page = Open(context, id);
        Select(page, "Curve");
        Assert.IsNotEmpty(page.FindAll("#edit-module"));
        Assert.IsEmpty(page.FindAll("#module-source, #refresh-modules, #show-meetings"));
        Assert.DoesNotContain("Registry", page.Markup);

        var editor = Open(context, draft.Id);
        Assert.IsEmpty(editor.FindAll("#upload-to-registry, #choose-registry-target"));
        Assert.DoesNotContain("Registry", editor.Markup);
        editor.Find("#save").Click();
        editor.WaitForAssertion(() => Assert.HasCount(1, context.Files.Saves));
        Assert.AreEqual(CurveId, DrawingFileSerializer.DeserializeModule(context.Files.Saves[0].Text).Module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId), "the file can be uploaded on the Registry's own page");
        editor.Find("#save-to-layout").Click();
        editor.WaitForAssertion(() => Assert.AreEqual($"drawing/{id}?updated=1", Address(context)));
        Assert.AreEqual("Corrected", Saved(context, id).Layout.Modules.Single().Module.Note);

        // Or the file downloaded from the Registry again.
        context.Files.FilesToOpen = [new("Curve.module.json", DrawingFileSerializer.Serialize(Curve(CurveId, "From the Registry's page")))];
        page = Open(context, id);
        page.Find("#add-files").Click();
        page.WaitForAssertion(() => Assert.AreEqual("0 modules added, 1 updated.", page.Find("#layout-status").TextContent));
        Assert.HasCount(requests, context.Registry.Requests);
    }

    [TestMethod]
    public void AUserWithoutAValidKeyIsToldThatModulesAreMaintainedInTheRegistry()
    {
        using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        var indicator = context.Render<global::Tellurian.Trains.Drawing.App.Layout.ProblemsIndicator>();
        indicator.Find("#problems-button").Click();
        var page = Open(context, id);
        context.Files.FilesToOpen = [new("Mine.module.json", DrawingFileSerializer.Serialize(Curve(name: "Mine")))];
        page.Find("#add-files").Click();
        page.WaitForAssertion(() => Assert.HasCount(1, page.FindAll(".layout-modules li")));
        Assert.IsEmpty(indicator.FindAll(".drawing-information"), "only modules that are registered");

        context.Files.FilesToOpen = [new("Curve.module.json", DrawingFileSerializer.Serialize(Curve(CurveId)))];
        page.Find("#add-files").Click();

        indicator.WaitForAssertion(() => Assert.StartsWith("1 module(s) in the layout are maintained in the Module Registry", indicator.Find(".drawing-information").TextContent.Trim()));
        Assert.AreEqual(SettingsPage.Url, indicator.Find(".drawing-information a").GetAttribute("href"));

        context.UseApiKey();
        indicator.WaitForAssertion(() => Assert.IsEmpty(indicator.FindAll(".drawing-information")));
    }

    [TestMethod]
    public void TheInformationGoesWhenTheLayoutDrawingCloses()
    {
        using var context = new AppTestContext();
        var (id, plan) = WithPlan(context);
        plan.Layout.Take(Curve(CurveId));
        context.Workbench.Drafts[id] = context.Workbench.Drafts[id] with { Json = DrawingFileSerializer.Serialize(plan) };
        var problems = context.Services.GetRequiredService<global::Tellurian.Trains.Drawing.App.Editors.DrawingProblems>();

        Open(context, id);
        Assert.HasCount(1, problems.Information);
        context.DisposeComponentsAsync().GetAwaiter().GetResult();

        Assert.IsEmpty(problems.Information);
    }

    [TestMethod]
    public async Task AModuleFromTheRegistryIsSavedThereAndReadBack()
    {
        await using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        var registry = new MeetingRegistry(context, Curve(CurveId), Tellby());
        registry[CurveId].Module.Revision = 4;
        var draft = await EditCurveAsync(context, id);

        var editor = Open(context, draft.Id);
        editor.Find("#save-to-layout").Click();
        editor.WaitForAssertion(() => Assert.AreEqual($"drawing/{id}?updated=1", Address(context)));

        Assert.AreEqual(5, registry[CurveId].Module.Revision, "a new revision");
        var module = Saved(context, id).Layout.Modules.Single(m => m.RegistryModuleId == CurveId).Module;
        Assert.AreEqual("Corrected", module.Note);
        Assert.AreEqual("Owner from the Registry", module.ModuleOwners, "the layout drawing has what the Registry wrote, not the draft");
        Assert.AreEqual(5, module.Revision);
        var after = context.Workbench.Drafts[draft.Id];
        Assert.AreEqual((false, false, 5), (after.HasUnsavedChanges, after.Layout!.HasChanges, after.Revision));
        Assert.AreEqual("Owner from the Registry", DrawingFileSerializer.DeserializeModule(after.Json).Module.ModuleOwners);

        var page = context.Render<DrawingPage>(p => p.Add(d => d.Id, id));
        Assert.IsEmpty(page.FindAll(".layout-modules .badge").Where(b => b.TextContent == "being edited"));
    }

    private static async Task<Draft> EditCurveAsync(AppTestContext context, Guid id)
    {
        var page = Open(context, id);
        Download(page);
        Select(page, "Curve");
        page.Find("#edit-module").Click();
        page.WaitForAssertion(() => Assert.HasCount(2, context.Workbench.Drafts));
        var draft = ModuleDraft(context);
        await EditAsync(context, draft.Id, m => m.Note = "Corrected");
        return draft;
    }

    [TestMethod]
    public async Task WhenTheRegistryRefusesTheLayoutDrawingIsNotChanged()
    {
        await using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        var registry = new MeetingRegistry(context, Curve(CurveId)) { UploadStatus = HttpStatusCode.Forbidden };
        var draft = await EditCurveAsync(context, id);
        var before = context.Workbench.Drafts[id].Json;

        var editor = Open(context, draft.Id);
        editor.Find("#save-to-layout").Click();
        editor.WaitForAssertion(() => Assert.Contains("didn't allow the upload (Not authorised)", editor.Find(".drawing-notices .error").TextContent));

        Assert.AreEqual(before, context.Workbench.Drafts[id].Json);
        Assert.IsNull(registry[CurveId].Module.Note);
        Assert.IsTrue(context.Workbench.Drafts[draft.Id].Layout!.HasChanges);
    }

    [TestMethod]
    public async Task ADrawingThatCannotBeReadBackComesWithTheNextUpdate()
    {
        await using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        var registry = new MeetingRegistry(context, Curve(CurveId));
        var draft = await EditCurveAsync(context, id);
        registry.CanRead = false;

        var editor = Open(context, draft.Id);
        editor.Find("#save-to-layout").Click();
        editor.WaitForAssertion(() => Assert.Contains("could not be read back", editor.Find(".drawing-notices .error").TextContent));
        Assert.IsNull(Saved(context, id).Layout.Modules.Single().Module.Note);
        Assert.AreEqual(1, context.Workbench.Drafts[draft.Id].Revision, "kept with the revision the Registry has");

        registry.CanRead = true;
        var page = Open(context, id);
        page.Find("#refresh-modules").Click();
        page.WaitForAssertion(() => Assert.AreEqual("0 modules added, 1 updated.", page.Find("#layout-status").TextContent));
        Autosave(context, page);
        Assert.AreEqual("Corrected", Saved(context, id).Layout.Modules.Single().Module.Note);
    }

    [TestMethod]
    public async Task TheParticipantAModuleIsRegisteredOnBringsIt()
    {
        await using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        var registry = new MeetingRegistry(context, Tellby()) { ResponsiblePerson = "Anna Andersson" };
        var page = Open(context, id);
        string? Person() => Saved(context, id).Layout.Modules.Single().ResponsiblePerson;
        void Refresh()
        {
            page.Find("#refresh-modules").Click();
            // The status of the refresh before is the same text, and stays until this one has begun: wait for this one to end.
            page.WaitForAssertion(() =>
            {
                Assert.IsFalse(page.Find("#refresh-modules").HasAttribute("aria-busy"));
                Assert.AreEqual("0 modules added, 1 updated.", page.Find("#layout-status").TextContent);
            });
            Autosave(context, page);
        }

        Download(page);
        Autosave(context, page);
        Assert.AreEqual("Anna Andersson", Person(), "not the owner");

        registry.ResponsiblePerson = "Bo Berg";
        Refresh();
        Assert.AreEqual("Bo Berg", Person());

        registry.ResponsiblePerson = null;
        Refresh();
        Assert.AreEqual("Bo Berg", Person(), "kept when the Registry doesn't tell");
    }

    [TestMethod]
    public async Task ChangesNotTakenToTheLayoutDrawingAreContinued()
    {
        await using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        _ = new MeetingRegistry(context, Curve(CurveId));
        var draft = await EditCurveAsync(context, id);

        var page = Open(context, id);
        Assert.AreEqual("being edited", page.Find(".layout-modules .badge").TextContent);
        Select(page, "Curve");
        page.Find("#edit-module").Click();
        page.WaitForAssertion(() => Assert.AreEqual($"drawing/{draft.Id}", Address(context)));

        Assert.AreEqual("Corrected", DrawingFileSerializer.DeserializeModule(context.Workbench.Drafts[draft.Id].Json).Module.Note);
    }

    [TestMethod]
    public void AMissingDrawingIsMadeFromWhatTheRegistryKnowsAndSavedThere()
    {
        using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        var registry = new MeetingRegistry(context, Tellby());
        context.Registry.Answers[$"GET modules/{TellbyId}/autodraw"] = () => (HttpStatusCode.OK, JsonSerializer.Serialize(
            new AutoDrawParameters { Name = "Tellby", Standard = TestCatalogue.FremoH0, Straight = 1750, Width = 500, NumberOfThroughTracks = 1, IsOperationPlace = true }, DrawingJsonContext.Default.AutoDrawParameters));
        var page = Open(context, id);
        Download(page);
        Select(page, "Tellby");
        Assert.IsEmpty(page.FindAll("#edit-module"));
        page.Find("#draw-module").Click();
        page.WaitForAssertion(() => Assert.AreEqual($"new/module?layout={id}&module=1", Address(context)));

        var form = context.Render<NewModulePage>();
        form.WaitForAssertion(() => Assert.Contains("Tellby", form.Find("#drawing-for").TextContent));
        Assert.AreEqual("Tellby", form.Find("#name").GetAttribute("value"));
        Assert.AreEqual("1750", form.Find("#straight").GetAttribute("value"));
        Assert.IsTrue(form.Find("#operation-location").HasAttribute("checked"));
        form.Find("form").Submit();
        form.WaitForAssertion(() => Assert.HasCount(2, context.Workbench.Drafts), TimeSpan.FromSeconds(5));
        var draft = context.Workbench.Drafts.Values.Single(d => d.Kind == DrawingFileKind.Module);
        Assert.IsTrue(draft.Layout!.HasChanges);

        var editor = Open(context, draft.Id);
        editor.Find("#save-to-layout").Click();
        editor.WaitForAssertion(() => Assert.AreEqual($"drawing/{id}?updated=1", Address(context)));

        Assert.IsTrue(registry[TellbyId].Module.HasDrawing);
        var module = Saved(context, id).Layout.Modules.Single().Module;
        Assert.IsTrue(module.HasDrawing);
        Assert.AreEqual("Tby", module.OperationLocation!.Signature);
        CollectionAssert.AreEqual(new[] { "1", "2" }, module.Tracks.Select(t => t.Designation).ToArray());
        Assert.AreEqual(TellbyId, module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId));
    }

    [TestMethod]
    public void AMissingDrawingCanBeTakenFromAFile()
    {
        using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        _ = new MeetingRegistry(context, Tellby());
        var page = Open(context, id);
        Download(page);
        Select(page, "Tellby");
        context.Files.FilesToOpen = [new("Other.module.json", DrawingFileSerializer.Serialize(Curve(CurveId, "Other")))];

        page.Find("#open-drawing").Click();
        page.WaitForAssertion(() => Assert.HasCount(2, context.Workbench.Drafts));

        var draft = ModuleDraft(context);
        var module = DrawingFileSerializer.DeserializeModule(draft.Json).Module;
        Assert.AreEqual("Tellby", module.Name);
        Assert.AreEqual(TellbyId, module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId));
        Assert.IsTrue(module.HasDrawing);
        Assert.IsTrue(draft.Layout!.IsFromRegistry);
    }

    [TestMethod]
    public void ARemovedModuleCanBeBroughtBack()
    {
        using var context = new AppTestContext();
        context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(true);
        var (id, _) = WithPlan(context);
        context.Files.FilesToOpen = [new("Curve.module.json", DrawingFileSerializer.Serialize(Curve()))];
        var page = Open(context, id);
        page.Find("#add-files").Click();
        page.WaitForAssertion(() => Assert.IsNotEmpty(page.FindAll(".layout-modules li")));

        Select(page, "Curve");
        page.Find("#remove-module").Click();
        page.WaitForAssertion(() => Assert.IsNotEmpty(page.FindAll("#no-modules")));
        page.Find("#undo").Click();

        Assert.HasCount(1, page.FindAll(".layout-modules li"));
    }

    [TestMethod]
    public void AModuleWithdrawnFromTheMeetingIsNamedButKept()
    {
        using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        _ = new MeetingRegistry(context, Curve(CurveId), Tellby());
        var page = Open(context, id);
        Download(page);
        _ = new MeetingRegistry(context, Tellby());

        page.Find("#refresh-modules").Click();

        page.WaitForAssertion(() => Assert.Contains("No longer registered for the meeting: Curve.", page.Find("#layout-status").TextContent));
        Assert.HasCount(2, page.FindAll(".layout-modules li"));
    }

    [TestMethod]
    public void EveryPaneHasHelp()
    {
        using var context = new AppTestContext();
        var (id, _) = WithPlan(context);
        var page = Open(context, id);
        Layout.HelpTests.AssertPaneHelp(page, ("archive", "File"), ("layoutmodules", "Modules"), ("layoutproperties", "Layout"));
    }
}
