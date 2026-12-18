using Tellurian.Trains.Drawing.Editing.Commands;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Layout drawings with simple modules for the tests: straights of 1 m, curves, and a junction with a third end.</summary>
internal static class TestPlan
{
    public const double ModuleLength = 1000;
    public const double ModuleWidth = 400;

    private static readonly EndProfile SingleTrack = Profile("Single", 0);
    private static readonly EndProfile DoubleTrack = Profile("Double", -23, 23);

    /// <summary>A layout drawing in a locality of 20 by 10 metres with its corner at the origin.</summary>
    public static LayoutDrawing Empty()
    {
        var layout = new LayoutDrawingContent();
        layout.Include(SingleTrack);
        layout.Include(DoubleTrack);
        var locality = new LocalityDrawing { Id = Guid.NewGuid(), Name = "Hall", Outline = PathDrawing.Rectangle(20000, 10000, Transform.Identity) };
        return new() { Id = Guid.NewGuid(), Name = "Plan", Locality = locality, Layout = layout };
    }

    public static int Straight(this LayoutDrawing plan, double length = ModuleLength, bool isDouble = false) =>
        plan.Module(new PathBuilder(Pose.Origin).Straight(length).Build(), isDouble ? DoubleTrack : SingleTrack);

    public static int Curve(this LayoutDrawing plan, double angle = 90, double radius = 2000) =>
        plan.Module(new PathBuilder(Pose.Origin).Curve(radius, angle).Build(), SingleTrack);

    /// <summary>A straight with a third end, Right 2, at the middle of its left long side, facing left.</summary>
    public static int Junction(this LayoutDrawing plan)
    {
        var id = plan.Straight();
        plan.Layout.FindModule(id)!.Module.Drawing.Exits.Add(new() { Label = "B", Direction = ExitSide.Right, EndProfile = new CatalogueReference(SingleTrack.Id, SingleTrack.Designation), Pose = new(new(ModuleLength / 2, ModuleWidth / 2), Angle.Quarter) });
        return id;
    }

    public static LayoutDrawing Do(this LayoutDrawing plan, params IEditCommand<LayoutDrawing>[] commands) => commands.Aggregate(plan, (p, c) => c.Apply(p));

    public static ExitReference Left(int id) => ExitReference.To(id, ExitPlace.Left);
    public static ExitReference Right(int id) => ExitReference.To(id, ExitPlace.Right);
    public static ExitReference Branch(int id) => ExitReference.To(id, new ExitPlace(ExitSide.Right, 2));

    private static int Module(this LayoutDrawing plan, SegmentPath mainPath, EndProfile profile)
    {
        var reference = new CatalogueReference(profile.Id, profile.Designation);
        var module = new Module { Id = Guid.NewGuid(), Name = $"M{plan.Layout.Modules.Count + 1}" };
        module.Drawing.MainPath = PathDrawing.From(mainPath);
        module.Drawing.Exits.Add(new() { Label = "L", Direction = ExitSide.Left, EndProfile = reference, Pose = mainPath.StartPose.Reversed() });
        module.Drawing.Exits.Add(new() { Label = "R", Direction = ExitSide.Right, EndProfile = reference, Pose = mainPath.EndPose });
        module.Drawing.TrackElements.Add(new StraightTrack { Start = Pose.Origin, Length = 100 });
        module.Drawing.Sections.Add(new() { Label = "1", Outline = Outline(mainPath) });
        // Counter-clockwise round the module: the right side (0) from L to R, the left side (1) back.
        module.Drawing.Sides.Add(new() { FromExit = ExitPlace.Left, ToExit = ExitPlace.Right, Path = PathDrawing.From(mainPath.Offset(-ModuleWidth / 2)) });
        module.Drawing.Sides.Add(new() { FromExit = ExitPlace.Right, ToExit = ExitPlace.Left, Path = PathDrawing.From(mainPath.Offset(ModuleWidth / 2).Reversed()) });
        return plan.Layout.Place(module).Id;
    }

    /// <summary>The main path with half the width on each side.</summary>
    private static PathDrawing Outline(SegmentPath path) =>
        PathDrawing.Polyline([.. Beside(path, -ModuleWidth / 2), .. Beside(path, ModuleWidth / 2).Reverse()], isClosed: true);

    /// <summary>Points along <paramref name="path"/> at <paramref name="offset"/> to its left, from its start to its end.</summary>
    private static IEnumerable<Point> Beside(SegmentPath path, double offset)
    {
        const int n = 12;
        return Enumerable.Range(0, n + 1).Select(i => path.PoseAt(path.Length * i / n)).Select(p => new Transform(p.Heading, p.Position.AsVector).Apply(new Point(0, offset)));
    }

    private static EndProfile Profile(string designation, params double[] offsets) => new()
    {
        Id = Guid.NewGuid(),
        Designation = designation,
        Scale = "H0",
        Tracks = [.. offsets.Select(o => new EndProfileTrack { Offset = o, Gauges = [16.5] })],
        GroundLine = PathDrawing.Polyline([new(-ModuleWidth / 2, -4), new(ModuleWidth / 2, -4)]),
        ScrewHoles = [new(new(-100, -56), 12), new(new(100, -56), 12)],
    };
}
