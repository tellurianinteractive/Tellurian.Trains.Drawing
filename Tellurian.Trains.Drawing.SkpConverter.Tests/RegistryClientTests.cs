using System.Net;
using System.Text;

namespace Tellurian.Trains.Drawing.SkpConverter.Tests;

[TestClass]
public sealed class RegistryClientTests
{
    private static readonly Uri ApiUrl = new("https://registry.example/api/");

    [TestMethod]
    public async Task TheModulesOfAGroupAreListedWithTheApiKey()
    {
        using var handler = new FakeHandler(HttpStatusCode.OK, """
            [{"id":901,"name":"Kurva 2","configurationLabel":null,"scale":"H0","standard":"MMM","numberOfThroughTracks":2,"length":800,
              "isStation":false,"hasDrawing":false,"hasSkpDrawing":true}]
            """);
        var client = Client(handler);

        var modules = await client.ModulesAsync(null, 12);

        Assert.AreEqual(new RegistryModule(901, "Kurva 2", null, "H0", "MMM", false, false, true), modules.Single());
        Assert.AreEqual("https://registry.example/api/modules?groupId=12", handler.Request!.RequestUri!.ToString(), StringComparer.Ordinal);
        Assert.AreEqual("key", handler.Request.Headers.GetValues(RegistryClient.ApiKeyHeader).Single(), StringComparer.Ordinal);
    }

    [TestMethod]
    public void AListOfModulesIsReadFromAFile()
    {
        var modules = RegistryClient.ReadModules("""
            [{"id":483,"name":"Munkeröd","configurationLabel":null,"scale":"H0","standard":"FREMO/H0-RE","isStation":true,"hasDrawing":true,"hasSkpDrawing":true}]
            """);

        Assert.AreEqual(new RegistryModule(483, "Munkeröd", null, "H0", "FREMO/H0-RE", true, true, true), modules.Single());
        Assert.ThrowsExactly<RegistryException>(() => RegistryClient.ReadModules("{}"));
    }

    [TestMethod]
    public async Task ARefusedApiKeyIsExplained()
    {
        using var handler = new FakeHandler(HttpStatusCode.Unauthorized, "");
        var client = Client(handler);

        var ex = await Assert.ThrowsExactlyAsync<RegistryException>(() => client.ModulesAsync(null, null));

        StringAssert.Contains(ex.Message, RegistryClient.ApiKeyVariable, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task AnUploadIsPostedToItsModule()
    {
        using var handler = new FakeHandler(HttpStatusCode.OK, """{"moduleId":901}""");
        var client = Client(handler);

        var result = await client.UploadAsync(901, "{}");

        Assert.IsTrue(result.IsSaved);
        Assert.AreEqual(HttpMethod.Post, handler.Request!.Method);
        Assert.AreEqual("https://registry.example/api/modules/901/drawing", handler.Request.RequestUri!.ToString(), StringComparer.Ordinal);
    }

    [TestMethod]
    public async Task ARefusedUploadGivesTheRegistrysReason()
    {
        using var handler = new FakeHandler(HttpStatusCode.Conflict, """{"title":"The drawing is older than the saved one.","key":"ModuleDrawingIsOlder"}""");
        var client = Client(handler);

        var result = await client.UploadAsync(901, "{}");

        Assert.AreEqual(new RegistryUploadResult(false, HttpStatusCode.Conflict, "The drawing is older than the saved one."), result);
    }

    [TestMethod]
    public async Task TheAutoDrawDataOfAModuleIsRead()
    {
        using var handler = new FakeHandler(HttpStatusCode.OK, """
            {"name":"Kurva 2","standard":"MMM-2R","radius":3250,"angle":15,"width":337,"numberOfThroughTracks":2,
             "exits":[{"label":"A","direction":"Undefined","endProfile":"2F337"}],"isEndOfLine":false}
            """);
        var client = Client(handler);

        var parameters = await client.AutoDrawParametersAsync(901);

        Assert.AreEqual("https://registry.example/api/modules/901/autodraw", handler.Request!.RequestUri!.ToString(), StringComparer.Ordinal);
        Assert.AreEqual("MMM-2R", parameters.Standard, StringComparer.Ordinal);
        Assert.AreEqual(3250, parameters.Radius);
        Assert.AreEqual("2F337", parameters.Exits.Single().EndProfile, StringComparer.Ordinal);
    }

    [TestMethod]
    public async Task UnreadableAutoDrawDataIsExplained()
    {
        using var handler = new FakeHandler(HttpStatusCode.OK, "[]");
        var client = Client(handler);

        await Assert.ThrowsExactlyAsync<RegistryException>(() => client.AutoDrawParametersAsync(901));
    }

    [TestMethod]
    public void TheFilesOfAModuleAreNamedByItsIdAndName()
    {
        var module = new RegistryModule(882, "MMM/FREMO övergång", "#1", "H0", "MMM", false, false, true);

        var conversion = Conversion.OfRegistry(module, "out", 87);

        Assert.AreEqual("882 MMM_FREMO övergång #1", module.FileName, StringComparer.Ordinal);
        Assert.AreEqual(Path.GetFullPath(Path.Combine("out", "skp", "882 MMM_FREMO övergång #1.skp")), conversion.Source, StringComparer.Ordinal);
        Assert.AreEqual(Path.GetFullPath(Path.Combine("out", "882 MMM_FREMO övergång #1.module.json")), conversion.Target, StringComparer.Ordinal);
        Assert.AreEqual("MMM/FREMO övergång", conversion.Name, StringComparer.Ordinal);
    }

    private static RegistryClient Client(FakeHandler handler) => new(new HttpClient(handler, disposeHandler: false), ApiUrl, "key");

    private sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }
}
