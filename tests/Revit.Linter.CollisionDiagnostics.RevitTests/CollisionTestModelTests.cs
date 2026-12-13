using Autodesk.Revit.DB.Electrical;
using Autodesk.Revit.DB.Mechanical;
using Autodesk.Revit.DB.Plumbing;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.CollisionDiagnostics.Infrastructure.Extensions;
using Revit.Linter.CollisionDiagnostics.Infrastructure.Services;
using Revit.Linter.CollisionDiagnostics.RevitTests.Infrastructure;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DocumentQueries.Abstractions.Services;
using Revit.Linter.Languages.Factories;
using Revit.Linter.Testing;
using Revit.Sugar;
using CollisionElementDiagnostic = Revit.Linter.CollisionDiagnostics.ElementDiagnostic;

namespace Revit.Linter.CollisionDiagnostics.RevitTests;

/// <summary>
/// Covers the collision-testing documents built by <c>CollisionTestModelService</c>:
/// linked walls and floors land on host walls and floors, and the touch-only
/// and isolated controls stay silent. Link expectations follow the text-only link reporting:
/// linked hits never enter the dependency list.
/// </summary>
public sealed class CollisionTestModelTests : RevitApiTest
{
    private const double Tolerance = 1e-6;

    private Document? _host;
    private string? _directory;

    [Before(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CreateModel()
    {
        CollisionTestModelResult result = new CollisionTestModelService().CreateHostWithTwoLinks(Application);
        _directory = Path.GetDirectoryName(result.HostPath);
        // Parallel tests build identically named hosts: match ours by saved path, not by title.
        _host = Application.Documents
            .OfType<Document>()
            .FirstOrDefault(candidate =>
                string.Equals(candidate.PathName, result.HostPath, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                $"The collision test host '{result.HostPath}' was not found among open documents.");
    }

    [After(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CloseModel()
    {
        _host?.Close(false);
        _host = null;
        if (_directory is not null && Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
        _directory = null;
    }

    [Test]
    public async Task Host_isolated_floor_is_valid()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_Floors'))", includeLinks: true);

        Floor hostFloor2 = FindHostFloor(100, 100, 110, 108);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostFloor2).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
    }

    [Test]
    public async Task Host_isolated_wall_is_valid()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_Walls'))", includeLinks: true);

        Wall hostWall4 = FindHostWall(50, 0, 1, 0);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostWall4).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
    }

    [Test]
    public async Task Touching_host_wall_is_valid()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_Walls'))", includeLinks: true);

        Wall hostWall5 = FindHostWall(60, 0, 1, 0);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostWall5).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
    }

    [Test]
    public async Task Link_wall_hits_host_wall()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_Walls'))", includeLinks: true);

        Wall hostWall1 = FindHostWall(0, 0, 1, 0);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostWall1).Single();
        string elementNames = string.Join(", ", (string[])feedback.AdditionalMessageArguments!["intersection.elementNames"]);
        int count = (int)feedback.AdditionalMessageArguments["intersection.count"];

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That(elementNames).Contains("[LinterCollisionLinkA]");
        await Assert.That(count).IsNotEqualTo(0);
    }

    [Test]
    public async Task Second_link_wall_hits_its_host_wall()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_Walls'))", includeLinks: true);

        Wall hostWall3 = FindHostWall(30, 0, 1, 0);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostWall3).Single();
        string elementNames = string.Join(", ", (string[])feedback.AdditionalMessageArguments!["intersection.elementNames"]);
        int count = (int)feedback.AdditionalMessageArguments["intersection.count"];

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That(elementNames).Contains("[LinterCollisionLinkB]");
        await Assert.That(count).IsNotEqualTo(0);
    }

    [Test]
    public async Task Link_cross_wall_hits_joint_free_host_wall()
    {
        // H6 stands clear of every host joint, so unlike the H1/H2 crossing its solid keeps
        // full volume along the crossing: the joint-free host-versus-link cross hit.
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_Walls'))", includeLinks: true);

        Wall hostWall6 = FindHostWall(80, 0, 0, 1);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostWall6).Single();
        string elementNames = string.Join(", ", (string[])feedback.AdditionalMessageArguments!["intersection.elementNames"]);
        int count = (int)feedback.AdditionalMessageArguments["intersection.count"];

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That(elementNames).Contains("[LinterCollisionLinkB]");
        await Assert.That(count).IsNotEqualTo(0);
    }

    [Test]
    public async Task Link_floor_hits_host_floor()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_Floors'))", includeLinks: true);

        Floor hostFloor1 = FindHostFloor(0, 0, 10, 8);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostFloor1).Single();
        string elementNames = string.Join(", ", (string[])feedback.AdditionalMessageArguments!["intersection.elementNames"]);

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That(elementNames).Contains("[LinterCollisionLinkA]");
    }

    private Wall FindHostWall(double originX, double originY, double directionX, double directionY)
    {
        foreach (Wall wall in new FilteredElementCollector(_host).OfClass(typeof(Wall)).Cast<Wall>())
        {
            if (wall.Location is not LocationCurve location || location.Curve is not Line line)
                continue;
            if (Math.Abs(line.Origin.X - originX) < Tolerance
                && Math.Abs(line.Origin.Y - originY) < Tolerance
                && Math.Abs(line.Direction.X - directionX) < Tolerance
                && Math.Abs(line.Direction.Y - directionY) < Tolerance)
                return wall;
        }

        throw new InvalidOperationException(
            $"Host wall at ({originX}, {originY}) along ({directionX}, {directionY}) was not found.");
    }

    private Floor FindHostFloor(double minX, double minY, double maxX, double maxY)
    {
        foreach (Floor floor in new FilteredElementCollector(_host).OfClass(typeof(Floor)).Cast<Floor>())
        {
            BoundingBoxXYZ? box = floor.get_BoundingBox(null);
            if (box is null)
                continue;
            if (Math.Abs(box.Min.X - minX) < Tolerance
                && Math.Abs(box.Min.Y - minY) < Tolerance
                && Math.Abs(box.Max.X - maxX) < Tolerance
                && Math.Abs(box.Max.Y - maxY) < Tolerance
                && Math.Abs(box.Max.Z) < 0.05
                && box.Max.Z > box.Min.Z + 0.05)
                return floor;
        }

        throw new InvalidOperationException(
            $"Host floor ({minX}, {minY})-({maxX}, {maxY}) was not found.");
    }

    [Test]
    public async Task Host_duct_crosses_host_pipe()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_DuctCurves') or builtincategory('OST_PipeCurves'))",
            includeLinks: false);

        Duct hostDuct1 = FindHostRun<Duct>(0, 2, 9, 1, 0, 0);
        Pipe hostPipe1 = FindHostRun<Pipe>(5, -2, 9, 0, 1, 0);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostDuct1).Single();
        long[] dependencyIds = [.. feedback.AdditionalTargetDependencies.OfType<Element>().Select(element => element.Id.IdValue())];

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That(dependencyIds).Contains(hostPipe1.Id.Value());
    }

    [Test]
    public async Task Host_isolated_duct_is_valid()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_DuctCurves') or builtincategory('OST_PipeCurves'))",
            includeLinks: true);

        Duct hostDuct3 = FindHostRun<Duct>(100, 102, 9, 1, 0, 0);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostDuct3).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
    }

    [Test]
    public async Task Link_pipe_hits_host_duct()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_DuctCurves') or builtincategory('OST_PipeCurves'))",
            includeLinks: true);

        Duct hostDuct1 = FindHostRun<Duct>(0, 2, 9, 1, 0, 0);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostDuct1).Single();
        string elementNames = string.Join(", ", (string[])feedback.AdditionalMessageArguments!["intersection.elementNames"]);
        int count = (int)feedback.AdditionalMessageArguments["intersection.count"];

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That(elementNames).Contains("[LinterCollisionLinkA]");
        await Assert.That(count).IsNotEqualTo(0);
    }

    [Test]
    public async Task Second_link_pipe_hits_its_host_duct()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_DuctCurves') or builtincategory('OST_PipeCurves'))",
            includeLinks: true);

        Duct hostDuct2 = FindHostRun<Duct>(30, 2, 9, 1, 0, 0);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostDuct2).Single();
        string elementNames = string.Join(", ", (string[])feedback.AdditionalMessageArguments!["intersection.elementNames"]);
        int count = (int)feedback.AdditionalMessageArguments["intersection.count"];

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That(elementNames).Contains("[LinterCollisionLinkB]");
        await Assert.That(count).IsNotEqualTo(0);
    }

    [Test]
    public async Task Tray_hits_duct_and_pipe()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_DuctCurves') or builtincategory('OST_PipeCurves'))",
            includeLinks: true);

        CableTray hostTray1 = FindHostRun<CableTray>(0, 2, 9, 1, 0, 0);
        Duct hostDuct1 = FindHostRun<Duct>(0, 2, 9, 1, 0, 0);
        Pipe hostPipe1 = FindHostRun<Pipe>(5, -2, 9, 0, 1, 0);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostTray1).Single();
        long[] dependencyIds = [.. feedback.AdditionalTargetDependencies.OfType<Element>().Select(element => element.Id.IdValue())];
        string elementNames = string.Join(", ", (string[])feedback.AdditionalMessageArguments!["intersection.elementNames"]);

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That(dependencyIds).Contains(hostDuct1.Id.Value());
        await Assert.That(dependencyIds).Contains(hostPipe1.Id.Value());
        await Assert.That(elementNames).Contains("[LinterCollisionLinkA]");
    }

    [Test]
    public async Task Host_isolated_tray_is_valid()
    {
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_DuctCurves') or builtincategory('OST_PipeCurves'))",
            includeLinks: true);

        CableTray hostTray3 = FindHostRun<CableTray>(100, 104, 9, 1, 0, 0);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, hostTray3).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
    }

    // Generic helpers must not constrain their type to a Revit API type: resolving
    // such a constraint before Revit is injected breaks the test session setup.
    // The constraint stays at the object level instead, with casts inside.
    private T FindHostRun<T>(
        double originX, double originY, double originZ, double directionX, double directionY, double directionZ)
        where T : class
    {
        foreach (Element run in new FilteredElementCollector(_host).OfClass(typeof(T)).Cast<Element>())
        {
            if (run.Location is not LocationCurve location || location.Curve is not Line line)
                continue;
            if (Math.Abs(line.Origin.X - originX) < Tolerance
                && Math.Abs(line.Origin.Y - originY) < Tolerance
                && Math.Abs(line.Origin.Z - originZ) < Tolerance
                && Math.Abs(line.Direction.X - directionX) < Tolerance
                && Math.Abs(line.Direction.Y - directionY) < Tolerance
                && Math.Abs(line.Direction.Z - directionZ) < Tolerance)
                return (T)(object)run;
        }

        throw new InvalidOperationException(
            $"Host {typeof(T).Name} run at ({originX}, {originY}, {originZ}) was not found.");
    }

    [Test]
    public async Task Joined_ducts_are_silent_with_flag()
    {
        (_, Duct second, _) = CreateConnectedDuctPair(_host!);
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_DuctCurves') or builtincategory('OST_DuctFitting'))",
            includeLinks: false,
            ignoreConnectedElements: true);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, second).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
    }

    [Test]
    public async Task Joined_ducts_are_silent_with_both_flags()
    {
        (_, Duct second, _) = CreateConnectedDuctPair(_host!);
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_DuctCurves') or builtincategory('OST_DuctFitting'))",
            includeLinks: false,
            ignoreConnectedElements: true,
            ignoreNestedFamilies: true);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, second).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
    }

    [Test]
    public async Task Connected_element_set_stops_after_one_connector_step()
    {
        (Duct first, Duct second, Duct third) = CreateDuctChain(_host!);
        var service = new GetConnectedElementIdsService(TestDocumentQueries.Create());

        HashSet<long> direct = service.Execute(first);
        HashSet<long> withNested = service.Execute(first, includeNestedFamilies: true);

        await Assert.That(direct).Contains(second.Id.Value());
        await Assert.That(direct).DoesNotContain(third.Id.Value());
        await Assert.That(withNested).Contains(second.Id.Value());
        await Assert.That(withNested).DoesNotContain(third.Id.Value());
    }

    [Test]
    public async Task Joined_ducts_are_reported_without_flag()
    {
        // The coincident pair genuinely overlaps: without the flag the joint
        // must be reported, which also proves the silence above comes from the flag.
        (Duct first, Duct second) = CreateCoincidentDuctPair(_host!);
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_DuctCurves') or builtincategory('OST_DuctFitting'))",
            includeLinks: false,
            ignoreConnectedElements: false);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, first).Single();
        long[] dependencyIds = [.. feedback.AdditionalTargetDependencies.OfType<Element>().Select(element => element.Id.IdValue())];

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That(dependencyIds).Contains(second.Id.Value());
    }

    [Test]
    public async Task Joined_duct_insulation_is_ignored_with_flag()
    {
        // The default project template has no duct insulation type, so the model comes
        // from the mechanical template, where insulation can be placed on a joined duct.
        Document document = CreateMechanicalDocument();
        try
        {
            (Duct first, Duct second) = CreateCoincidentDuctPair(document);
            DuctInsulation insulation = CreateDuctInsulation(document, first);
            DuctLining lining = CreateDuctLining(document, first);
            CollisionElementDiagnostic withFlag = CreateDiagnostic(
                "instance", includeLinks: false, ignoreConnectedElements: true);
            CollisionElementDiagnostic withBothFlags = CreateDiagnostic(
                "instance",
                includeLinks: false,
                ignoreConnectedElements: true,
                ignoreNestedFamilies: true);
            CollisionElementDiagnostic withoutFlag = CreateDiagnostic(
                "instance", includeLinks: false, ignoreConnectedElements: false);
            var connectedIds = new GetConnectedElementIdsService(TestDocumentQueries.Create());

            DiagnosticFeedback fromDuct = withFlag.Execute(document, null, second).Single();
            DiagnosticFeedback fromInsulation = withFlag.Execute(document, null, insulation).Single();
            DiagnosticFeedback fromDuctWithBothFlags = withBothFlags.Execute(document, null, second).Single();
            DiagnosticFeedback fromInsulationWithBothFlags =
                withBothFlags.Execute(document, null, insulation).Single();
            DiagnosticFeedback withoutFlagFeedback = withoutFlag.Execute(document, null, second).Single();
            HashSet<long> idsOfSecond = connectedIds.Execute(second);
            HashSet<long> idsOfLining = connectedIds.Execute(lining);
            HashSet<long> idsOfSecondWithNested = connectedIds.Execute(second, includeNestedFamilies: true);
            HashSet<long> idsOfLiningWithNested = connectedIds.Execute(lining, includeNestedFamilies: true);
            long[] dependencyIds =
            [
                .. withoutFlagFeedback.AdditionalTargetDependencies
                    .OfType<Element>()
                    .Select(element => element.Id.IdValue())
            ];

            await Assert.That(fromDuct.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
            await Assert.That(fromInsulation.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
            await Assert.That(fromDuctWithBothFlags.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
            await Assert.That(fromInsulationWithBothFlags.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
            await Assert.That(withoutFlagFeedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
            await Assert.That(dependencyIds).Contains(insulation.Id.Value());
            await Assert.That(idsOfSecond).Contains(insulation.Id.Value());
            await Assert.That(idsOfSecond).Contains(lining.Id.Value());
            await Assert.That(idsOfLining).Contains(second.Id.Value());
            await Assert.That(idsOfSecondWithNested).Contains(insulation.Id.Value());
            await Assert.That(idsOfSecondWithNested).Contains(lining.Id.Value());
            await Assert.That(idsOfLiningWithNested).Contains(second.Id.Value());
        }
        finally
        {
            document.Close(false);
        }
    }

    [Test]
    public async Task Insulation_and_its_host_are_never_checked()
    {
        Document document = CreateMechanicalDocument();
        try
        {
            // Separate ducts keep insulation and lining from meeting each other: this test
            // covers only the pair of an insulation or lining element with its own host.
            Duct insulatedDuct = CreateDuct(document, 160);
            Duct linedDuct = CreateDuct(document, 180);
            DuctInsulation insulation = CreateDuctInsulation(document, insulatedDuct);
            DuctLining lining = CreateDuctLining(document, linedDuct);
            CollisionElementDiagnostic diagnostic = CreateDiagnostic(
                "instance", includeLinks: false, ignoreConnectedElements: false);

            DiagnosticFeedback fromInsulatedDuct = diagnostic.Execute(document, null, insulatedDuct).Single();
            DiagnosticFeedback fromInsulation = diagnostic.Execute(document, null, insulation).Single();
            DiagnosticFeedback fromLinedDuct = diagnostic.Execute(document, null, linedDuct).Single();
            DiagnosticFeedback fromLining = diagnostic.Execute(document, null, lining).Single();

            await Assert.That(fromInsulatedDuct.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
            await Assert.That(fromInsulation.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
            await Assert.That(fromLinedDuct.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
            await Assert.That(fromLining.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
        }
        finally
        {
            document.Close(false);
        }
    }

    [Test]
    public async Task Insulation_and_lining_on_one_host_are_never_checked()
    {
        Document document = CreateMechanicalDocument();
        try
        {
            Duct duct = CreateDuct(document, 160);
            DuctInsulation insulation = CreateDuctInsulation(document, duct);
            DuctLining lining = CreateDuctLining(document, duct);
            CollisionElementDiagnostic diagnostic = CreateDiagnostic(
                "instance", includeLinks: false, ignoreConnectedElements: false);

            DiagnosticFeedback fromInsulation = diagnostic.Execute(document, null, insulation).Single();
            DiagnosticFeedback fromLining = diagnostic.Execute(document, null, lining).Single();

            await Assert.That(fromInsulation.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
            await Assert.That(fromLining.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
        }
        finally
        {
            document.Close(false);
        }
    }

    [Test]
    public async Task Insulation_and_its_host_are_checked_when_skip_is_off()
    {
        Document document = CreateMechanicalDocument();
        try
        {
            Duct duct = CreateDuct(document, 160);
            DuctInsulation insulation = CreateDuctInsulation(document, duct);
            CollisionElementDiagnostic diagnostic = CreateDiagnostic(
                "instance",
                includeLinks: false,
                ignoreConnectedElements: false,
                ignoreInsulationHostCollisions: false);

            DiagnosticFeedback fromDuct = diagnostic.Execute(document, null, duct).Single();
            DiagnosticFeedback fromInsulation = diagnostic.Execute(document, null, insulation).Single();

            await Assert.That(fromDuct.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
            await Assert.That(fromInsulation.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        }
        finally
        {
            document.Close(false);
        }
    }

    [Test]
    public async Task Pipe_insulation_and_its_host_are_never_checked()
    {
        Document document = CreatePlumbingDocument();
        try
        {
            Pipe pipe = CreatePipe(document, 160);
            PipeInsulation insulation = CreatePipeInsulation(document, pipe);
            CollisionElementDiagnostic diagnostic = CreateDiagnostic(
                "instance", includeLinks: false, ignoreConnectedElements: false);

            DiagnosticFeedback fromPipe = diagnostic.Execute(document, null, pipe).Single();
            DiagnosticFeedback fromInsulation = diagnostic.Execute(document, null, insulation).Single();

            await Assert.That(fromPipe.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
            await Assert.That(fromInsulation.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
        }
        finally
        {
            document.Close(false);
        }
    }

    [Test]
    public async Task Unjoined_crossing_duct_is_reported_with_flag()
    {
        (Duct first, _, Duct crossing) = CreateConnectedDuctPair(_host!);
        CollisionElementDiagnostic diagnostic = CreateDiagnostic(
            "instance and (builtincategory('OST_DuctCurves') or builtincategory('OST_DuctFitting'))",
            includeLinks: false,
            ignoreConnectedElements: true);

        DiagnosticFeedback feedback = diagnostic.Execute(_host!, null, crossing).Single();
        long[] dependencyIds = [.. feedback.AdditionalTargetDependencies.OfType<Element>().Select(element => element.Id.IdValue())];

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That(dependencyIds).Contains(first.Id.Value());
    }

    // Two collinear ducts joined end to end by a direct connector joint (an empty document
    // has no fitting family for NewElbowFitting) plus a third duct crossing the first one
    // without any connection. The joint area is clear of every other test-model element.
    private static (Duct First, Duct Second, Duct Crossing) CreateConnectedDuctPair(Document document)
    {
        Level level = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().First();
        MechanicalSystemType systemType = FirstType<MechanicalSystemType>(document);
        DuctType ductType = FirstType<DuctType>(document);

        using Transaction transaction = new(document, "Create connected duct pair for collision tests");
        transaction.Start();
        Duct first = Duct.Create(
            document, systemType.Id, ductType.Id, level.Id, new XYZ(100, 120, 9), new XYZ(112, 120, 9));
        Duct second = Duct.Create(
            document, systemType.Id, ductType.Id, level.Id, new XYZ(112, 120, 9), new XYZ(124, 120, 9));
        Duct crossing = Duct.Create(
            document, systemType.Id, ductType.Id, level.Id, new XYZ(106, 114, 9), new XYZ(106, 126, 9));
        XYZ joint = new(112, 120, 9);
        FindConnectorNear(first, joint).ConnectTo(FindConnectorNear(second, joint));
        transaction.Commit();
        return (first, second, crossing);
    }

    // Three collinear ducts joined end to end by direct connector joints. The middle duct is
    // one connector step from the first, the last duct is two steps away.
    private static (Duct First, Duct Second, Duct Third) CreateDuctChain(Document document)
    {
        Level level = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().First();
        MechanicalSystemType systemType = FirstType<MechanicalSystemType>(document);
        DuctType ductType = FirstType<DuctType>(document);

        using Transaction transaction = new(document, "Create connected duct chain for collision tests");
        transaction.Start();
        Duct first = Duct.Create(
            document, systemType.Id, ductType.Id, level.Id, new XYZ(100, 140, 9), new XYZ(110, 140, 9));
        Duct second = Duct.Create(
            document, systemType.Id, ductType.Id, level.Id, new XYZ(110, 140, 9), new XYZ(120, 140, 9));
        Duct third = Duct.Create(
            document, systemType.Id, ductType.Id, level.Id, new XYZ(120, 140, 9), new XYZ(130, 140, 9));
        FindConnectorNear(first, new XYZ(110, 140, 9)).ConnectTo(FindConnectorNear(second, new XYZ(110, 140, 9)));
        FindConnectorNear(second, new XYZ(120, 140, 9)).ConnectTo(FindConnectorNear(third, new XYZ(120, 140, 9)));
        transaction.Commit();
        return (first, second, third);
    }

    // Two coincident ducts joined end to end by a direct connector joint: the pair
    // genuinely overlaps, so it is reported unless connected elements are ignored.
    // Placed clear of every other test-model element.
    private static (Duct First, Duct Second) CreateCoincidentDuctPair(Document document)
    {
        Level level = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().First();
        MechanicalSystemType systemType = FirstType<MechanicalSystemType>(document);
        DuctType ductType = FirstType<DuctType>(document);

        using Transaction transaction = new(document, "Create coincident duct pair for collision tests");
        transaction.Start();
        Duct first = Duct.Create(
            document, systemType.Id, ductType.Id, level.Id, new XYZ(140, 120, 9), new XYZ(150, 120, 9));
        Duct second = Duct.Create(
            document, systemType.Id, ductType.Id, level.Id, new XYZ(140, 120, 9), new XYZ(150, 120, 9));
        FindConnectorNear(first, new XYZ(140, 120, 9)).ConnectTo(FindConnectorNear(second, new XYZ(150, 120, 9)));
        transaction.Commit();
        return (first, second);
    }

    private static Duct CreateDuct(Document document, double originX)
    {
        Level level = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().First();
        MechanicalSystemType systemType = FirstType<MechanicalSystemType>(document);
        DuctType ductType = FirstType<DuctType>(document);

        using Transaction transaction = new(document, "Create duct for collision tests");
        transaction.Start();
        Duct duct = Duct.Create(
            document, systemType.Id, ductType.Id, level.Id,
            new XYZ(originX, 120, 9), new XYZ(originX + 10, 120, 9));
        transaction.Commit();
        return duct;
    }

    private static Pipe CreatePipe(Document document, double originX)
    {
        Level level = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().First();
        PipingSystemType systemType = FirstType<PipingSystemType>(document);
        PipeType pipeType = FirstType<PipeType>(document);

        using Transaction transaction = new(document, "Create pipe for collision tests");
        transaction.Start();
        Pipe pipe = Pipe.Create(
            document, systemType.Id, pipeType.Id, level.Id,
            new XYZ(originX, 120, 9), new XYZ(originX + 10, 120, 9));
        transaction.Commit();
        return pipe;
    }

    // The default project template has no duct or pipe insulation type, so the insulation
    // tests take the document from the installed mechanical or plumbing template.
    private static Document CreateMechanicalDocument() => CreateTemplateDocument("Mechanical");

    private static Document CreatePlumbingDocument() => CreateTemplateDocument("Plumbing");

    private static Document CreateTemplateDocument(string kind)
    {
        string root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Autodesk", $"RVT {Application.VersionNumber}", "Templates");
        string? template = Directory.Exists(root)
            ? Directory.GetFiles(root, $"*{kind}*.rte", SearchOption.AllDirectories).FirstOrDefault()
            : null;
        if (template is null)
            throw new InvalidOperationException(
                $"The Revit {Application.VersionNumber} installation has no {kind.ToLowerInvariant()} template to build the insulation model.");
        return Application.NewProjectDocument(template);
    }

    private static DuctInsulation CreateDuctInsulation(Document document, Duct duct)
    {
        using Transaction transaction = new(document, "Add duct insulation for collision tests");
        transaction.Start();
        DuctInsulation? insulation = DuctInsulation.Create(
            document, duct.Id, ElementId.InvalidElementId, 0.1);
        transaction.Commit();
        return insulation ?? throw new InvalidOperationException(
            "The mechanical template has no default duct insulation type.");
    }

    private static DuctLining CreateDuctLining(Document document, Duct duct)
    {
        using Transaction transaction = new(document, "Add duct lining for collision tests");
        transaction.Start();
        DuctLining? lining = DuctLining.Create(
            document, duct.Id, ElementId.InvalidElementId, 0.1);
        transaction.Commit();
        return lining ?? throw new InvalidOperationException(
            "The mechanical template has no default duct lining type.");
    }

    private static PipeInsulation CreatePipeInsulation(Document document, Pipe pipe)
    {
        using Transaction transaction = new(document, "Add pipe insulation for collision tests");
        transaction.Start();
        PipeInsulation? insulation = PipeInsulation.Create(
            document, pipe.Id, ElementId.InvalidElementId, 0.1);
        transaction.Commit();
        return insulation ?? throw new InvalidOperationException(
            "The plumbing template has no default pipe insulation type.");
    }

    private static Connector FindConnectorNear(MEPCurve run, XYZ point)
    {
        Connector? nearest = null;
        double nearestDistance = double.MaxValue;
        foreach (Connector connector in run.ConnectorManager.Connectors)
        {
            double distance = connector.Origin.DistanceTo(point);
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            nearest = connector;
        }

        if (nearest is null)
            throw new InvalidOperationException(
                $"The {run.Id.Value()} run has no connectors to join.");
        return nearest;
    }

    private static T FirstType<T>(Document document) where T : class
    {
        T? type = new FilteredElementCollector(document).OfClass(typeof(T)).Cast<T>().FirstOrDefault();
        if (type is null)
            throw new InvalidOperationException(
                $"The collision test document has no {typeof(T).Name} to build the connected corner.");
        return type;
    }

    private static CollisionElementDiagnostic CreateDiagnostic(
        string take,
        bool includeLinks,
        bool ignoreConnectedElements = false,
        bool ignoreNestedFamilies = false,
        bool ignoreInsulationHostCollisions = true) =>
        CollisionDiagnosticFactory.Create(
            take,
            "'all'",
            includeLinks: includeLinks,
            ignoreConnectedElements: ignoreConnectedElements,
            ignoreNestedFamilies: ignoreNestedFamilies,
            ignoreInsulationHostCollisions: ignoreInsulationHostCollisions);
}
