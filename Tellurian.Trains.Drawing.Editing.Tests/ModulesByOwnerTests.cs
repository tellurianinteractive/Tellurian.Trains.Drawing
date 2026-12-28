using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Drawing.Editing.Reports;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>The report of the modules used in a layout drawing: grouped by owner, and no owner on two pages.</summary>
[TestClass]
public sealed class ModulesByOwnerTests
{
    private const int MostModulesOnAPage = (int)((OwnerReportLayout.ListHeight - OwnerReportLayout.OwnerHeight) / OwnerReportLayout.ModuleHeight);

    private static OwnerModules Owner(string name, int modules) =>
        new(name, [.. Enumerable.Range(1, modules).Select(i => new ReportedModule($"{name} {i}", null, null))]);

    private static IReadOnlyList<OwnerModules> Report(params (string Name, string? Owners, string? Prefix)[] modules)
    {
        var plan = TestPlan.Empty();
        int? previous = null;
        foreach (var (name, owners, prefix) in modules)
        {
            var id = plan.Straight();
            var module = plan.Layout.FindModule(id)!.Module;
            (module.Name, module.ModuleOwners, module.Prefix) = (name, owners, prefix);
            plan = previous is int after ? plan.Do(LayoutPlanCommands.Append(TestPlan.Right(after), id)) : plan.Do(LayoutPlanCommands.Place(id, new(new(5000, 5000), Angle.Zero)));
            previous = id;
        }
        plan.Straight();
        return ModulesByOwner.Of(plan, LayoutScene.Of(plan), m => m.Name);
    }

    [TestMethod]
    public void PlacedModulesAreGroupedByOwner()
    {
        var report = Report(("Zeta", "Bo", null), ("Curve", "Anna", null), ("Alfa", " bo ", null));

        CollectionAssert.AreEqual(new[] { "Anna", "Bo" }, report.Select(o => o.Owner).ToArray(), "the module that isn't placed is left out");
        CollectionAssert.AreEqual(new[] { "Alfa", "Zeta" }, report[1].Modules.Select(m => m.Name).ToArray());
        Assert.AreEqual(TestPlan.ModuleLength, report[0].Modules.Single().Length!.Value, TestTolerance.Precision);
    }

    [TestMethod]
    public void AModuleWithSeveralOwnersIsListedOnceUnderAllOfThem()
    {
        var report = Report(("Alfa", "Bo, Anna", null), ("Beta", "Anna,Bo", null));

        Assert.HasCount(2, report.Single().Modules);
        Assert.AreEqual("Bo, Anna", report.Single().Owner);
    }

    [TestMethod]
    public void WithoutOwnersThePrefixIsUsedAndThoseWithNeitherComeLast()
    {
        var report = Report(("Alfa", null, null), ("Beta", " ", "SF"));

        CollectionAssert.AreEqual(new[] { "SF", null }, report.Select(o => o.Owner).ToArray());
    }

    [TestMethod]
    public void OwnersShareAPageUntilTheNextDoesNotFit()
    {
        var pages = OwnerReportLayout.Pages([Owner("A", 5), Owner("B", 5), Owner("C", MostModulesOnAPage), Owner("D", 1)]);

        CollectionAssert.AreEqual(new[] { "A,B", "C", "D" }, pages.Select(p => string.Join(',', p.Owners.Select(o => o.Owner))).ToArray());
        Assert.IsTrue(pages.All(p => p.Scale == 1));
    }

    [TestMethod]
    public void AnOwnerWithMoreThanAPageIsWrittenSmallerOnItsOwnPage()
    {
        var large = Owner("B", 2 * MostModulesOnAPage);
        var pages = OwnerReportLayout.Pages([Owner("A", 1), large, Owner("C", 1)]);

        Assert.HasCount(3, pages);
        Assert.AreSame(large, pages[1].Owners.Single());
        Assert.IsLessThan(1, pages[1].Scale);
        Assert.AreEqual(OwnerReportLayout.ListHeight, OwnerReportLayout.HeightOf(large) * pages[1].Scale, TestTolerance.Precision);
    }

    [TestMethod]
    public void NothingPlacedGivesNoPages() => Assert.IsEmpty(OwnerReportLayout.Pages(Report()));
}
