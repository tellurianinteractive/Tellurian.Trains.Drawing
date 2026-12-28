using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Drawing.Editing.Reports;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>The report of the modules used in a layout drawing: grouped by the person who brings them, and no person on two pages.</summary>
[TestClass]
public sealed class ModulesByPersonTests
{
    private const int MostModulesOnAPage = (int)((PersonReportLayout.ListHeight - PersonReportLayout.PersonHeight) / PersonReportLayout.ModuleHeight);

    private static PersonModules Person(string name, int modules) =>
        new(name, [.. Enumerable.Range(1, modules).Select(i => new ReportedModule($"{name} {i}", null, null, null))]);

    private static IReadOnlyList<PersonModules> Report(params (string Name, string? Person, string? Owners, string? Prefix)[] modules)
    {
        var plan = TestPlan.Empty();
        int? previous = null;
        foreach (var (name, person, owners, prefix) in modules)
        {
            var id = plan.Straight();
            var module = plan.Layout.FindModule(id)!.Module;
            (module.Name, module.ModuleOwners, module.Prefix) = (name, owners, prefix);
            plan = previous is int after ? plan.Do(LayoutPlanCommands.Append(TestPlan.Right(after), id)) : plan.Do(LayoutPlanCommands.Place(id, new(new(5000, 5000), Angle.Zero)));
            plan = plan.Do(LayoutPlanCommands.SetResponsiblePerson(id, person));
            previous = id;
        }
        plan.Straight();
        return ModulesByPerson.Of(plan, LayoutScene.Of(plan), m => m.Name);
    }

    [TestMethod]
    public void PlacedModulesAreGroupedByThePersonWhoBringsThemWhoeverOwnsThem()
    {
        var report = Report(("Zeta", "Bo", "Module Club", null), ("Curve", "Anna", "Bo", null), ("Alfa", " bo ", "Anna, Bo", null));

        CollectionAssert.AreEqual(new[] { "Anna", "Bo" }, report.Select(p => p.Person).ToArray(), "the module that isn't placed is left out");
        CollectionAssert.AreEqual(new[] { ("Alfa", "Anna, Bo"), ("Zeta", "Module Club") }, report[1].Modules.Select(m => (m.Name, m.Owners!)).ToArray());
        Assert.AreEqual(TestPlan.ModuleLength, report[0].Modules.Single().Length!.Value, TestTolerance.Precision);
    }

    [TestMethod]
    public void ModulesThatNobodyIsGivenForComeLastAndTheirOwnersAreNeverTakenAsResponsible()
    {
        var report = Report(("Alfa", null, "Anna", null), ("Beta", " ", " ", "SF"), ("Gamma", "Zoe", null, null));

        CollectionAssert.AreEqual(new[] { "Zoe", null }, report.Select(p => p.Person).ToArray());
        CollectionAssert.AreEqual(new[] { "Anna", "SF" }, report[1].Modules.Select(m => m.Owners).ToArray(), "the prefix when there are no owners' names");
        Assert.IsNull(report[0].Modules.Single().Owners);
    }

    [TestMethod]
    public void GivingTheResponsiblePersonLeavesThePlanBeforeAsItWas()
    {
        var plan = TestPlan.Empty();
        var id = plan.Straight();

        var changed = LayoutPlanCommands.SetResponsiblePerson(id, " Anna ").Apply(plan);

        Assert.AreEqual("Anna", changed.Layout.FindModule(id)!.ResponsiblePerson, "also for a module that isn't placed");
        Assert.IsNull(plan.Layout.FindModule(id)!.ResponsiblePerson, "kept for undo");
        Assert.IsNull(LayoutPlanCommands.SetResponsiblePerson(id, "").Apply(changed).Layout.FindModule(id)!.ResponsiblePerson);
    }

    [TestMethod]
    public void PersonsShareAPageUntilTheNextDoesNotFit()
    {
        var pages = PersonReportLayout.Pages([Person("A", 5), Person("B", 5), Person("C", MostModulesOnAPage), Person("D", 1)]);

        CollectionAssert.AreEqual(new[] { "A,B", "C", "D" }, pages.Select(page => string.Join(',', page.Persons.Select(p => p.Person))).ToArray());
        Assert.IsTrue(pages.All(p => p.Scale == 1));
    }

    [TestMethod]
    public void APersonWithMoreThanAPageIsWrittenSmallerOnItsOwnPage()
    {
        var large = Person("B", 2 * MostModulesOnAPage);
        var pages = PersonReportLayout.Pages([Person("A", 1), large, Person("C", 1)]);

        Assert.HasCount(3, pages);
        Assert.AreSame(large, pages[1].Persons.Single());
        Assert.IsLessThan(1, pages[1].Scale);
        Assert.AreEqual(PersonReportLayout.ListHeight, PersonReportLayout.HeightOf(large) * pages[1].Scale, TestTolerance.Precision);
    }

    [TestMethod]
    public void NothingPlacedGivesNoPages() => Assert.IsEmpty(PersonReportLayout.Pages(Report()));
}
