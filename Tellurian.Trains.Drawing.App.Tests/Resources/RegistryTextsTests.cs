using System.Globalization;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Layout;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Drawing.App.Translations;

namespace Tellurian.Trains.Drawing.App.Tests.Resources;

/// <summary>Without a valid API key, no document tells about the Module Registry, except how to get a key.</summary>
[TestClass]
public sealed partial class RegistryTextsTests
{
    /// <summary>The Registry, or something of it, in the app's languages.</summary>
    [GeneratedRegex("Registry|[Mm]odul-?[Rr]egist|[Rr]egistret|[Rr]egisteret|\\bRegisters?\\b", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Mentioned();

    /// <summary>Documents not looked at: the settings' help tells how to get a key.</summary>
    private static readonly string[] Exempt = ["HelpSettings"];

    [TestMethod]
    [DataRow("Open files<registry>, or fetch them</registry>.", "Open files, or fetch them.", "Open files.")]
    [DataRow("One. <registry>Two.</registry> Three.", "One. Two. Three.", "One. Three.")]
    [DataRow("- a\n- <registry>b</registry>\n- c", "- a\n- b\n- c", "- a\n- c")]
    [DataRow("a\n\n## <registry>Heading</registry>\n\n<registry>b\n\nc</registry>\n\nd", "a\n\n## Heading\n\nb\n\nc\n\nd", "a\n\n\n\nd")]
    [DataRow("- <registry>b.</registry> c", "- b. c", "- c")]
    [DataRow("a <b>bold</b>", "a <b>bold</b>", "a <b>bold</b>")]
    public void WhatIsMarkedIsShownOrLeftOut(string text, string shown, string hidden)
    {
        Assert.AreEqual(shown, RegistryTexts.Shown(text, isShown: true));
        Assert.AreEqual(hidden, RegistryTexts.Shown(text, isShown: false));
    }

    [TestMethod]
    public void NoDocumentTellsAboutTheRegistryUnlessMarked()
    {
        foreach (var file in Directory.GetFiles(RepositoryPaths.Content, "*.md").Where(f => !Exempt.Contains(Path.GetFileName(f).Split('.')[0])))
        {
            // The title isn't shown: the page has its own.
            var lines = RegistryTexts.Shown(File.ReadAllText(file), isShown: false).Split('\n').Where(l => !l.StartsWith("# ", StringComparison.Ordinal));
            foreach (var line in lines) Assert.IsFalse(Mentioned().IsMatch(line), $"{Path.GetFileName(file)}: {line}");
        }
    }

    [TestMethod]
    public void EveryMarkIsClosed()
    {
        foreach (var file in Directory.GetFiles(RepositoryPaths.Content, "*.md").Concat(Directory.GetFiles(Path.Combine(RepositoryPaths.Translations, "Resources"), "*.resx")))
        {
            var text = File.ReadAllText(file).Replace("&lt;", "<", StringComparison.Ordinal).Replace("&gt;", ">", StringComparison.Ordinal);
            Assert.AreEqual(Regex.Count(text, "<registry>"), Regex.Count(text, "</registry>"), Path.GetFileName(file));
            Assert.DoesNotContain("registry>", RegistryTexts.Shown(text, isShown: false), Path.GetFileName(file));
        }
    }

    [TestMethod]
    [DataRow("ModuleOwnersHelp"), DataRow("CatalogueEmpty"), DataRow("ScaleHelp"), DataRow("LocalitiesIntro"), DataRow("NoLocalities"), DataRow("ImportChoiceNote"), DataRow("NewEndProfileFrom")]
    [DataRow("NewLocalityDrawingFrom"), DataRow("ImportEndProfileIntro"), DataRow("EndProfileToUpdateHelp"), DataRow("NewLayoutDrawingIntro"), DataRow("NoLayoutModules")]
    public void TheUiTextsDependOnTheKeyToo(string key)
    {
        using var context = new AppTestContext();
        var texts = context.Services.GetRequiredService<Texts>();
        var culture = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var language in new[] { "en", "sv-SE", "de-DE", "da-DK", "nb-NO" })
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
                Assert.IsFalse(Mentioned().IsMatch(texts[key]), $"{language}: {texts[key]}");
                Assert.DoesNotContain("registry>", texts[key]);
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = culture;
        }
    }

    [TestMethod]
    public void TheHelpChangesWhenTheKeyIsFoundValid()
    {
        using var context = new AppTestContext();
        var help = context.Render<HelpButton>(p => p.Add(h => h.For, "Archive"));
        help.Find("button.help-toggle").Click();
        help.WaitForAssertion(() => Assert.Contains("Discard draft", help.Find(".help-popover-body").TextContent));
        Assert.DoesNotContain("Registry", help.Find(".help-popover-body").TextContent);
        help.Find(".help-backdrop").Click();

        context.UseApiKey();
        help.Find("button.help-toggle").Click();

        help.WaitForAssertion(() => Assert.Contains("Upload to the Module Registry", help.Find(".help-popover-body").TextContent));
    }

    [TestMethod]
    public void HowToGetAKeyIsAlwaysTold()
    {
        using var context = new AppTestContext();
        var help = context.Render<HelpButton>(p => p.Add(h => h.For, "Settings"));
        help.Find("button.help-toggle").Click();
        help.WaitForAssertion(() => Assert.Contains("Getting an API key", help.Find(".help-popover-body").TextContent));
    }

    [TestMethod]
    public void TheWelcomePageLinksToWhyModuleDraw()
    {
        using var context = new AppTestContext();
        Assert.AreEqual("why", context.Render<InformationPage>().Find("#why-module-draw").GetAttribute("href"));

        var page = context.Render<WhyModuleDrawPage>();

        page.WaitForAssertion(() => Assert.Contains("made for exactly this one job", page.Markup));
        Assert.AreEqual("Why Module Draw?", page.Find("h1").TextContent);
        Assert.DoesNotContain("Module Registry", page.Markup);
    }

    [TestMethod]
    public void TheWelcomePageTellsAboutTheRegistryOnlyWithAKey()
    {
        using var context = new AppTestContext();
        var page = context.Render<InformationPage>();
        page.WaitForAssertion(() => Assert.Contains("file formats are open", page.Markup));
        Assert.DoesNotContain("Module Registry", page.Markup);

        context.UseApiKey();

        page.WaitForAssertion(() => Assert.Contains("Module Registry", page.Markup));
    }
}
