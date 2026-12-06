namespace Tellurian.Trains.Drawing.Import.Skp.Tests;

[TestClass]
public sealed class Transform3DTests
{
    [TestMethod]
    public void AMatrixInColumnOrderMovesAndTurnsAPoint()
    {
        // A quarter turn about the z axis, then 10 along x: (1, 0, 5) goes to (10, 1, 5).
        var transform = Transform3D.FromColumnOrder([0, 1, 0, 0, -1, 0, 0, 0, 0, 0, 1, 0, 10, 0, 0, 1]);

        var (x, y, z) = transform.Apply(1, 0, 5);

        Assert.AreEqual(10, x, Precision);
        Assert.AreEqual(1, y, Precision);
        Assert.AreEqual(5, z, Precision);
    }

    [TestMethod]
    public void AScaleKeptInTheLastValueDividesThePoint()
    {
        var transform = Transform3D.FromColumnOrder([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0.5]);

        var (x, y, _) = transform.Apply(3, 4, 0);

        Assert.AreEqual(6, x, Precision);
        Assert.AreEqual(8, y, Precision);
    }

    [TestMethod]
    public void AGroupInsideAGroupIsPlacedByTheInnerFirst()
    {
        var outer = Transform3D.FromColumnOrder([0, 1, 0, 0, -1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]);
        var inner = Transform3D.FromColumnOrder([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 10, 0, 0, 1]);

        var (x, y, _) = outer.Then(inner).Apply(1, 0, 0);

        // Moved to (11, 0), then turned a quarter: (0, 11).
        Assert.AreEqual(0, x, Precision);
        Assert.AreEqual(11, y, Precision);
    }
}
