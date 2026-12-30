using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tellurian.Localization;
using Tellurian.Localization.DependencyInjection;
using Tellurian.Localization.Implementatioms;
using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Storage;
using Tellurian.Trains.Drawing.App.Tests.Fakes;
using Tellurian.Trains.Drawing.App.Translations;
using Tellurian.Trains.Drawing.App.Translations.Resources;

namespace Tellurian.Trains.Drawing.App.Tests;

/// <summary>
/// A bUnit context with the app's services, an in-memory workbench and a fake file service. The user's catalogue is the
/// test catalogue (<see cref="AppTestCatalogue"/>), as if imported, unless <c>withCatalogue</c> is false: the app has no
/// catalogue of its own.
/// </summary>
internal sealed class AppTestContext : BunitContext
{
    // Pages that load Markdown documents render again when the document is read; the first read in a test run
    // can take more than bUnit's default second when all test projects run in parallel. A wait that passes returns at once.
    static AppTestContext() => DefaultWaitTimeout = TimeSpan.FromSeconds(10);

    public AppTestContext(bool canSaveInPlace = true, bool withCatalogue = true)
    {
        Files = new(canSaveInPlace);
        if (withCatalogue) Workbench.Values[CatalogueService.UserCatalogueKey] = AppTestCatalogue.Json;
        Services.AddLanguageService(AppLanguages.All);
        Services.AddResxResourceProviders([typeof(AppTexts)]);
        Services.AddSingleton<Texts>();
        Services.AddSingleton(sp => new RegistryTexts(() => sp.GetRequiredService<global::Tellurian.Trains.Drawing.App.Settings.SettingsService>().HasValidApiKey));
        // The app fetches the Markdown documents over HTTP; the tests read the same files from the source folder.
        Services.AddKeyedSingleton<IResourceProvider>(ContentDocuments.MarkdownProvider, new MarkdownResourceProvider(RepositoryPaths.Content, AppLanguages.Neutral));
        Services.AddScoped<ContentDocuments>();
        Services.AddSingleton<TimeProvider>(Time);
        Services.AddSingleton<IWorkbench>(Workbench);
        Services.AddSingleton<global::Tellurian.Trains.Drawing.App.Editors.PaneStates>();
        Services.AddSingleton<global::Tellurian.Trains.Drawing.App.Editors.DrawingProblems>();
        Services.AddSingleton<IFileService>(Files);
        Services.AddSingleton<DrawingDocuments>();
        Services.AddSingleton<DraftCleanup>();
        Services.AddSingleton<global::Tellurian.Trains.Drawing.App.Settings.SettingsService>();
        Services.AddSingleton(new ModuleRegistryClient(new HttpClient(Registry)));
        Services.AddSingleton<CatalogueService>();
        Services.AddSingleton<RegistryDrawingService>();
        Services.AddSingleton<ApiKeyChecker>();
        Services.AddSingleton<global::Tellurian.Trains.Drawing.App.Layouts.LayoutModuleService>();
        Services.AddSingleton<SafeReload>();
        // An instance, which the container doesn't dispose: the interop it uses can only be disposed asynchronously.
        Services.AddSingleton(new BrowserEnvironment(new FilesInterop(JSInterop.JSRuntime)));
        Services.AddSingleton<BrowserDialogs>();
        Services.AddSingleton<CatalogueProblems>();
        Services.AddSingleton<global::Tellurian.Trains.Drawing.App.Errors.ErrorReports>();
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./Editors/ModuleTracksPane.razor.js").Mode = JSRuntimeMode.Loose;
    }

    /// <summary>Chooses the country with the two-letter <paramref name="code"/> in the settings, e.g. SE for the MMM standards.</summary>
    public void UseCountry(string code) =>
        UseSettings(s => s with { CountryId = global::Tellurian.Trains.Drawing.App.Settings.Countries.All.Single(c => c.Code == code).Id });

    /// <summary>A Module Registry API key in the settings that the Registry has accepted, which fetching from and uploading to the Registry need.</summary>
    public void UseApiKey(string apiKey = "secret-key") => UseSettings(s => s with { ApiKey = apiKey, AcceptedApiKey = apiKey });

    private void UseSettings(Func<global::Tellurian.Trains.Drawing.App.Settings.UserSettings, global::Tellurian.Trains.Drawing.App.Settings.UserSettings> change)
    {
        var settings = Services.GetRequiredService<global::Tellurian.Trains.Drawing.App.Settings.SettingsService>();
        settings.SaveAsync(change(settings.GetAsync().Result)).Wait();
    }

    public InMemoryWorkbench Workbench { get; } = new();
    public FakeFileService Files { get; }
    public FakeRegistryHandler Registry { get; } = new();
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 11, 14, 12, 0, 0, TimeSpan.Zero));
}
