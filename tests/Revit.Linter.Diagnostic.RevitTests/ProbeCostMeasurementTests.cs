using System.Diagnostics;
using System.Globalization;
using Autodesk.Revit.DB;
using Microsoft.Extensions.Logging.Abstractions;
using Nice3point.TUnit.Revit;
using Nice3point.TUnit.Revit.Executors;
using Revit.Linter.ElementDiagnostics.Diagnostics.FragileFamilyParameters;
using TUnit.Core.Executors;

namespace Revit.Linter.Diagnostic.RevitTests;

/// <summary>
/// Measures where one probe spends its time. Four routes run on the same family and the same
/// parameter: a commit that changes nothing, a commit that only carries the failure handling options,
/// a commit that sets the parameter, and the whole <see cref="TypeProbeSession"/> path the check uses.
/// </summary>
/// <remarks>
/// The template family has no geometry, so the Revit share measured here is a floor: it says what a
/// commit costs before regeneration does real work, not what it costs in a heavy family. The last
/// difference, the probe route minus the plain set route, is the part the check itself owns and does
/// not depend on the document.
/// </remarks>
public sealed class ProbeCostMeasurementTests : RevitApiTest
{
    private const int WarmupCount = 3;
    private const int MeasuredCount = 20;
    private const double FirstValue = 2.0;
    private const double ValueStep = 0.01;

    private Document? _familyDocument;

    [Before(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CreateDocument() =>
        _familyDocument = FamilyTestDocuments.OpenModelFamilyTemplate(Application);

    [After(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CloseDocument() => _familyDocument?.Close(false);

    [Test]
    public async Task Probe_cost_is_measured_apart_from_the_revit_commit()
    {
        Document document = _familyDocument!;
        FamilyParameter parameter;
        using (Transaction transaction = new(document, "Create labeled dimension"))
        {
            transaction.Start();
            parameter = AddWidthParameter(document);
            LabelDimension(document, parameter);
            transaction.Commit();
        }

        FamilyManager manager = document.FamilyManager;
        FamilyType type = EnsureCurrentType(document);
        string typeName = type.Name;
        double value = type.AsDouble(parameter) ?? 0;

        Measurement emptyCommit;
        Measurement optionsCommit;
        Measurement setCommit;
        Measurement probeRoute;
        using (TransactionGroup group = new(document, "Measure the probe cost"))
        {
            group.Start();
            emptyCommit = Measure(_ => CommitEmpty(document));
            optionsCommit = Measure(_ => CommitWithFailureHandling(document));
            setCommit = Measure(index => CommitSet(document, manager, parameter, FirstValue + (index * ValueStep)));
            using TypeProbeSession session = new(
                document, manager, type, NullLogger<TypeProbeSession>.Instance);
            probeRoute = Measure(index => session.Probe(parameter, FirstValue + (index * ValueStep), false));
            group.RollBack();
        }

        string report = string.Format(
            CultureInfo.InvariantCulture,
            "SHRD0043 probe cost on a model family template ({0} runs, warmup {1}), ms\n" +
            "empty commit           : {2}\n" +
            "failure options commit : {3}\n" +
            "set and commit         : {4}\n" +
            "probe route            : {5}\n" +
            "check overhead         : {6:F3} (median probe minus median set)\n" +
            "failure options        : {7:F3} (median options minus median empty)\n" +
            "set and regenerate     : {8:F3} (median set minus median options)\n",
            MeasuredCount,
            WarmupCount,
            emptyCommit,
            optionsCommit,
            setCommit,
            probeRoute,
            probeRoute.Median - setCommit.Median,
            optionsCommit.Median - emptyCommit.Median,
            setCommit.Median - optionsCommit.Median);
        string path = Path.Combine(Path.GetTempPath(), "revit-linter-probe-cost.txt");
        // The test project also compiles for net48 on older Revit versions, where the async
        // overload does not exist.
#pragma warning disable S6966
        File.WriteAllText(path, report);
#pragma warning restore S6966
        Console.WriteLine(report);

        await Assert.That(manager.CurrentType.Name).IsEqualTo(typeName);
        await Assert.That(manager.CurrentType.AsDouble(parameter) ?? 0).IsEqualTo(value);
        await Assert.That(File.Exists(path)).IsTrue();
    }

    private static Measurement Measure(Action<int> action)
    {
        for (int index = 0; index < WarmupCount; index++) action(index);

        List<double> samples = new(MeasuredCount);
        for (int index = 0; index < MeasuredCount; index++)
        {
            long started = Stopwatch.GetTimestamp();
            action(index);
            samples.Add((Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency);
        }

        return new Measurement(samples);
    }

    // A template family has no types until one is created, and a probe needs a current one.
    private static FamilyType EnsureCurrentType(Document document)
    {
        FamilyManager manager = document.FamilyManager;
        if (manager.CurrentType is { } current) return current;

        using Transaction transaction = new(document, "Create the measured type");
        transaction.Start();
        FamilyType type = manager.NewType("Measured");
        manager.CurrentType = type;
        transaction.Commit();
        return type;
    }

    private static void CommitEmpty(Document document)
    {
        using Transaction transaction = new(document, "Measure empty commit");
        transaction.Start();
        transaction.Commit();
    }

    private static void CommitWithFailureHandling(Document document)
    {
        FailureCollector collector = new();
        using Transaction transaction = new(document, "Measure failure options");
        FailureHandlingOptions options = transaction.GetFailureHandlingOptions();
        options.SetFailuresPreprocessor(collector);
        options.SetClearAfterRollback(true);
        transaction.SetFailureHandlingOptions(options);
        transaction.Start();
        transaction.Commit(options);
    }

    private static void CommitSet(
        Document document, FamilyManager manager, FamilyParameter parameter, double value)
    {
        using Transaction transaction = new(document, "Measure set");
        transaction.Start();
        manager.Set(parameter, value);
        transaction.Commit();
    }

    private static FamilyParameter AddWidthParameter(Document document)
    {
        FamilyManager manager = document.FamilyManager;
#if IS2021
        return manager.AddParameter("Width", BuiltInParameterGroup.PG_GEOMETRY, ParameterType.Length, false);
#else
        return manager.AddParameter("Width", GroupTypeId.Geometry, SpecTypeId.Length, false);
#endif
    }

    private static void LabelDimension(Document document, FamilyParameter parameter)
    {
        View view = FindView(document);
        ReferencePlane left = document.FamilyCreate.NewReferencePlane(
            new XYZ(0, 0, 0), new XYZ(0, 0, 10), new XYZ(1, 0, 0), view);
        ReferencePlane right = document.FamilyCreate.NewReferencePlane(
            new XYZ(10, 0, 0), new XYZ(10, 0, 10), new XYZ(1, 0, 0), view);
        // A headless document exposes no geometric reference for a plane until it regenerates.
        document.Regenerate();

        ReferenceArray references = new();
        references.Append(left.GetReference());
        references.Append(right.GetReference());

        Dimension dimension = document.FamilyCreate.NewDimension(
            view, Line.CreateBound(new XYZ(0, 0, 0), new XYZ(10, 0, 0)), references);
        dimension.FamilyLabel = parameter;
    }

    // A headless Revit session opens the family without an active view, so the tests create their
    // dimensions in the template's floor plan instead.
    private static View FindView(Document document)
    {
        if (document.ActiveView is { } active) return active;
        foreach (View view in new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>())
        {
            if (!view.IsTemplate && view.ViewType == ViewType.FloorPlan) return view;
        }

        throw new InvalidOperationException("The family document has no floor plan view.");
    }

    // Median first: one slow commit in a run must not move the number the report quotes.
    private readonly record struct Measurement(IReadOnlyList<double> Samples)
    {
        public double Median => Samples.OrderBy(sample => sample).ElementAt(Samples.Count / 2);

        // The test project also compiles for net48 on older Revit versions, where string.Create does
        // not exist.
#pragma warning disable S6618
        public override string ToString() => FormattableString.Invariant(
            $"median {Median,8:F3}  min {Samples.Min(),8:F3}  max {Samples.Max(),8:F3}  mean {Samples.Average(),8:F3}");
#pragma warning restore S6618
    }
}
