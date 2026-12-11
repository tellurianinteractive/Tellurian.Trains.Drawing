using Tellurian.Trains.Drawing.App.Interop;

namespace Tellurian.Trains.Drawing.App.Tests.Interop;

[TestClass]
public sealed class BrowserErrorsTests
{
    [TestMethod]
    public void MissingStackIsLeftOut() =>
        Assert.AreEqual("The state had changed since it was read from disk.", BrowserErrors.FirstLine("The state had changed since it was read from disk.\nundefined"));

    [TestMethod]
    public void StackIsLeftOut() =>
        Assert.AreEqual("Permission to write the file was denied.", BrowserErrors.FirstLine("Permission to write the file was denied.\r\nError: Permission\n    at write (files.js:110:51)"));

    [TestMethod]
    public void MessageWithoutStackIsKept() =>
        Assert.AreEqual("Quota exceeded", BrowserErrors.FirstLine("Quota exceeded"));
}
