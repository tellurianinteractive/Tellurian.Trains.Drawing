using System.Net;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Drawing.App.Settings;

namespace Tellurian.Trains.Drawing.App.Tests.Catalogues;

/// <summary>The Registry blocks an address for a week after two calls without a valid key, so a key is asked about once, and never a text that can't be one.</summary>
[TestClass]
public sealed class ApiKeyCheckerTests
{
    private const string Key = "0b9f6a1e-7d7c-4a39-8a53-0d1c2b3a4f55";

    private static ApiKeyChecker Checker(AppTestContext context) => context.Services.GetRequiredService<ApiKeyChecker>();

    private static SettingsService Settings(AppTestContext context) => context.Services.GetRequiredService<SettingsService>();

    private static Task EnterAsync(AppTestContext context, string key) => Settings(context).SaveAsync(new() { ApiKey = key });

    [TestMethod]
    public async Task AKeyIsAskedAboutOnceAndRemembered()
    {
        await using var context = new AppTestContext();
        await EnterAsync(context, Key);
        context.Registry.Json = "[]";
        Assert.IsNull(await Settings(context).ApiKeyAsync(), "not used until it is known to be valid");

        Assert.AreEqual(ApiKeyState.Valid, (await Checker(context).CheckAsync()).State);
        await Checker(context).CheckAsync();

        Assert.AreEqual(Key, context.Registry.Requests.Single().ApiKey);
        Assert.AreEqual(Key, await new SettingsService(context.Workbench).ApiKeyAsync(), "also after a restart");
    }

    [TestMethod]
    public async Task ARejectedKeyIsNotSentAgainUnlessTheUserAsks()
    {
        await using var context = new AppTestContext();
        await EnterAsync(context, Key);
        context.Registry.Status = HttpStatusCode.Unauthorized;

        Assert.AreEqual(ApiKeyState.Rejected, (await Checker(context).CheckAsync()).State);
        await Checker(context).CheckAsync();
        await Checker(context).CheckAtStartAsync();
        Assert.HasCount(1, context.Registry.Requests);

        context.Registry.Status = HttpStatusCode.OK;
        context.Registry.Json = "[]";
        Assert.AreEqual(ApiKeyState.Valid, (await Checker(context).CheckAsync(again: true)).State, "the user has been given access since");
    }

    [TestMethod]
    public async Task WhatCannotBeAKeyIsNeverSent()
    {
        await using var context = new AppTestContext();
        await EnterAsync(context, Key[..^1]);

        Assert.AreEqual(ApiKeyState.Malformed, (await Checker(context).CheckAsync(again: true)).State);

        Assert.IsEmpty(context.Registry.Requests);
    }

    [TestMethod]
    [DataRow(HttpStatusCode.Forbidden, DisplayName = "The address is blocked")]
    [DataRow(HttpStatusCode.InternalServerError)]
    public async Task AnAnswerThatIsNotAboutTheKeyTellsNothingOfIt(HttpStatusCode status)
    {
        await using var context = new AppTestContext();
        await EnterAsync(context, Key);
        context.Registry.Status = status;

        var check = await Checker(context).CheckAsync();

        Assert.AreEqual(ApiKeyState.NotChecked, check.State);
        Assert.IsNotNull(check.Problem);
        Assert.IsNull(await Settings(context).ApiKeyAsync());
    }

    [TestMethod]
    public async Task AKeyWithdrawnLaterIsNoticedAtTheFirstCall()
    {
        await using var context = new AppTestContext();
        context.UseApiKey(Key);
        _ = Checker(context);
        context.Registry.Status = HttpStatusCode.Unauthorized;

        await Assert.ThrowsExactlyAsync<ModuleRegistryException>(() => context.Services.GetRequiredService<CatalogueService>().FetchFromModuleRegistryAsync());

        Assert.AreEqual(ApiKeyState.Rejected, Settings(context).ApiKeyState);
        Assert.IsNull(await Settings(context).ApiKeyAsync());
    }

    [TestMethod]
    public async Task AnotherKeyIsNotTakenForChecked()
    {
        await using var context = new AppTestContext();
        context.UseApiKey(Key);

        await Settings(context).SaveAsync(await Settings(context).GetAsync() with { ApiKey = Guid.NewGuid().ToString() });

        Assert.AreEqual(ApiKeyState.NotChecked, Settings(context).ApiKeyState);
    }

    [TestMethod]
    public void TheSettingsPageChecksTheKeyWhenItIsSaved()
    {
        using var context = new AppTestContext();
        context.Registry.Status = HttpStatusCode.Unauthorized;
        var page = context.Render<SettingsPage>();
        page.WaitForElement("#apiKey").Change(Key);
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.Contains("doesn't accept the key", page.Find("#api-key-state").TextContent));

        page.Find("form").Submit();
        Assert.HasCount(1, context.Registry.Requests, "saving other settings doesn't try it again");

        context.Registry.Status = HttpStatusCode.OK;
        context.Registry.Json = "[]";
        page.Find("#check-api-key").Click();
        page.WaitForAssertion(() => Assert.Contains("accepts the key", page.Find("#api-key-state").TextContent));
    }

    [TestMethod]
    public async Task APageIsEnabledWhenItsKeyIsFoundValid()
    {
        await using var context = new AppTestContext();
        await EnterAsync(context, Key);
        context.Registry.Json = "[]";
        var page = context.Render<Tellurian.Trains.Drawing.App.Layout.FileMenu>();
        Assert.IsTrue(page.Find("#registry-modules-link").HasAttribute("disabled"), "shown, but can't be chosen");
        var catalogue = context.Render<CataloguePage>();
        Assert.IsEmpty(catalogue.FindAll("#fetch-registry"));

        await Checker(context).CheckAtStartAsync();

        page.WaitForAssertion(() => Assert.AreEqual("registry/modules", page.Find("#registry-modules-link").GetAttribute("href")));
        catalogue.WaitForAssertion(() => Assert.IsNotEmpty(catalogue.FindAll("#fetch-registry")));
    }
}
