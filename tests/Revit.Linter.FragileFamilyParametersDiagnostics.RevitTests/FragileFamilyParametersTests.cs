using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.FragileFamilyParametersDiagnostics;
using Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;
using Revit.TransactionMemoryCache.Abstractions.Services;

namespace Revit.Linter.FragileFamilyParametersDiagnostics.RevitTests;

public sealed class FragileFamilyParametersTests : ModelFamilyDocumentTestBase
{
    private const double Width = 5.0;

    [Test]
    public async Task Length_parameter_uses_the_length_domain()
    {
        Document document = _familyDocument!;
        FamilyParameter parameter;
        using (Transaction transaction = new(document, "Create width parameter"))
        {
            transaction.Start();
            parameter = AddWidthParameter(document);
            transaction.Commit();
        }

        bool created = ProbeDomain.TryCreate(parameter, out ProbeDomain? domain);

        await Assert.That(created).IsTrue();
        await Assert.That(domain!.IsWholeNumbers).IsFalse();
        await Assert.That(domain.SuppressZeroPoint).IsTrue();
        await Assert.That(domain.Floor).IsEqualTo(0);
        double capMeters = UnitUtils.ConvertFromInternalUnits(domain.Cap, UnitTypeId.Meters);
        await Assert.That(Math.Abs(capMeters - 10)).IsLessThan(0.001);
    }

    [Test]
    public async Task Integer_parameter_is_probed_in_whole_numbers()
    {
        Document document = _familyDocument!;
        FamilyParameter parameter;
        using (Transaction transaction = new(document, "Create integer parameter"))
        {
            transaction.Start();
            parameter = AddIntegerParameter(document, "Quantity");
            transaction.Commit();
        }

        bool created = ProbeDomain.TryCreate(parameter, out ProbeDomain? domain);

        await Assert.That(created).IsTrue();
        await Assert.That(domain!.IsWholeNumbers).IsTrue();
        await Assert.That(domain.Step).IsEqualTo(1);
        await Assert.That(domain.Cap).IsEqualTo(100);
    }

    [Test]
    public async Task Dimension_label_is_a_candidate()
    {
        Document document = _familyDocument!;
        string name;
        using (Transaction transaction = new(document, "Create labeled dimension"))
        {
            transaction.Start();
            FamilyParameter parameter = AddWidthParameter(document);
            LabelDimension(document, parameter);
            name = FamilyParameterText.ReadName(parameter);
            transaction.Commit();
        }

        LabeledParameterScan.Result scan = LabeledParameterScan.Collect(document);
        List<string> names = scan.Parameters
            .Select(parameter => FamilyParameterText.ReadName(parameter))
            .ToList();

        await Assert.That(names).Contains(name);
        await Assert.That(scan.Dimensions).IsGreaterThanOrEqualTo(1);
    }

    [Test]
    public async Task Number_parameter_without_a_label_is_not_a_candidate()
    {
        Document document = _familyDocument!;
        string name;
        using (Transaction transaction = new(document, "Create number parameter"))
        {
            transaction.Start();
            name = AddNumberParameter(document, "Count" + Guid.NewGuid().ToString("N")).Definition.Name;
            transaction.Commit();
        }

        LabeledParameterScan.Result scan = LabeledParameterScan.Collect(document);
        List<string> names = scan.Parameters
            .Select(parameter => FamilyParameterText.ReadName(parameter))
            .ToList();

        await Assert.That(names).DoesNotContain(name);
    }

    [Test]
    public async Task Probe_leaves_the_current_type_and_its_values_unchanged()
    {
        Document document = _familyDocument!;
        FamilyParameter parameter;
        using (Transaction transaction = new(document, "Create labeled dimension"))
        {
            transaction.Start();
            parameter = AddWidthParameter(document);
            LabelDimension(document, parameter);
            document.FamilyManager.NewType("Wide");
            document.FamilyManager.CurrentType = FindType(document, "Wide");
            document.FamilyManager.Set(parameter, Width * 2);
            transaction.Commit();
        }
        var diagnostic = CreateDiagnostic();

        // The verdict depends on whether Revit rejects zero or one for this geometry; the state of
        // the family after the run does not.
        diagnostic.Execute(document, null, document.OwnerFamily);

        FamilyManager manager = document.FamilyManager;
        await Assert.That(manager.CurrentType.Name).IsEqualTo("Wide");
        await Assert.That(ReadWidth(document, "Wide", parameter)).IsEqualTo(Width * 2);
    }

    [Test]
    public async Task Only_owning_family_is_checked_by_filter()
    {
        Document host = _familyDocument!;
        Document nested = FamilyTestDocuments.OpenModelFamilyTemplate(Application);
        Family nestedFamily;
        try
        {
            nestedFamily = nested.LoadFamily(host);
        }
        finally
        {
            nested.Close(false);
        }
        var filter = new FragileFamilyParametersDiagnosticFilter();

        await Assert.That(filter.IsRelevantFor(host, host.OwnerFamily)).IsTrue();
        await Assert.That(filter.IsRelevantFor(host, nestedFamily)).IsFalse();
    }

    [Test]
    public async Task Check_runs_in_family_documents_only()
    {
        var filter = new FragileFamilyParametersDiagnosticDocumentFilter();
        await Assert.That(filter.IsRelevantFor(_familyDocument!)).IsTrue();

        Document projectDocument = Application.NewProjectDocument(UnitSystem.Metric);
        try
        {
            await Assert.That(filter.IsRelevantFor(projectDocument)).IsFalse();
        }
        finally
        {
            projectDocument.Close(false);
        }
    }

    [Test]
    public async Task Check_is_in_preview_and_runs_on_demand()
    {
        ElementDiagnosticId identity = FragileFamilyParametersDiagnosticIdCollector.FragileFamilyParameters;

        await Assert.That(identity.IsActive).IsTrue();
        await Assert.That(identity.IsPreview).IsTrue();
        await Assert.That(identity.RunsOnDemand).IsTrue();
    }

    [Test]
    public async Task Point_at_zero_is_not_a_finding()
    {
        await Assert.That(InvalidRegion.IsZeroPoint(0)).IsTrue();
        await Assert.That(InvalidRegion.IsZeroPoint(Width)).IsFalse();
    }

    // The solid follows both reference planes, and a locked dimension holds its width. The labeled
    // dimension between the planes still drives the parameter, so any other value pulls a bound face
    // against the locked width and Revit rejects it: the parameter cannot be changed.
    [Test]
    public async Task A_bound_face_with_a_locked_width_makes_every_change_fragile()
    {
        Document document = _familyDocument!;
        FamilyParameter parameter;
        double value;
        using (Transaction transaction = new(document, "Over-constrain the width"))
        {
            transaction.Start();
            parameter = AddWidthParameter(document);
            OverConstrainWidth(document, parameter);
            document.FamilyManager.NewType("Locked");
            FamilyType type = FindType(document, "Locked");
            document.FamilyManager.CurrentType = type;
            value = type.AsDouble(parameter) ?? double.NaN;
            transaction.Commit();
        }

        IReadOnlyList<DiagnosticFeedback> findings =
            CreateDiagnostic().Execute(document, null, document.OwnerFamily);

        await Assert.That(findings.Count).IsEqualTo(1);
        await Assert.That(findings[0].Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        Dictionary<string, object> arguments = findings[0].AdditionalMessageArguments!;
        await Assert.That(arguments["parameterName"]).IsEqualTo("Width");
        await Assert.That(arguments["typeName"]).IsEqualTo("Locked");
        await Assert.That((string)arguments["ranges"]).IsNotEmpty();
        await Assert.That((string)arguments["error"]).IsNotEmpty();
        await Assert.That(FindType(document, "Locked").AsDouble(parameter) ?? double.NaN).IsEqualTo(value);
    }

    [Test]
    public async Task Types_with_equal_checked_values_have_equal_signatures()
    {
        Document document = _familyDocument!;
        FamilyParameter parameter;
        using (Transaction transaction = new(document, "Create equal types"))
        {
            transaction.Start();
            parameter = AddWidthParameter(document);
            LabelDimension(document, parameter);
            FamilyManager manager = document.FamilyManager;
            manager.NewType("A");
            manager.CurrentType = FindType(document, "A");
            manager.Set(parameter, Width);
            manager.NewType("B");
            manager.CurrentType = FindType(document, "B");
            manager.Set(parameter, Width);
            transaction.Commit();
        }

        IReadOnlyList<FamilyParameter> parameters = [parameter];
        string signatureA = ProbeSignature.Build(FindType(document, "A"), parameters);
        string signatureB = ProbeSignature.Build(FindType(document, "B"), parameters);
        await Assert.That(signatureB).IsEqualTo(signatureA);

        using (Transaction transaction = new(document, "Change one type"))
        {
            transaction.Start();
            document.FamilyManager.CurrentType = FindType(document, "B");
            document.FamilyManager.Set(parameter, Width * 2);
            transaction.Commit();
        }

        string changed = ProbeSignature.Build(FindType(document, "B"), parameters);
        await Assert.That(changed).IsNotEqualTo(signatureA);
    }

    [Test]
    public async Task Second_run_reads_the_transaction_cache()
    {
        Document document = _familyDocument!;
        using (Transaction transaction = new(document, "Create labeled dimension"))
        {
            transaction.Start();
            FamilyParameter parameter = AddWidthParameter(document);
            LabelDimension(document, parameter);
            transaction.Commit();
        }

        var cache = new FakeTransactionCache();
        var diagnostic = new FragileFamilyParametersDiagnostic(
            NullLogger<FragileFamilyParametersDiagnostic>.Instance, cache, cache);

        diagnostic.Execute(document, null, document.OwnerFamily);
        diagnostic.Execute(document, null, document.OwnerFamily);

        await Assert.That(cache.FactoryCalls).IsEqualTo(1);
        await Assert.That(cache.Hits).IsEqualTo(1);
        await Assert.That(cache.DeinitializeCalls).IsEqualTo(1);
        await Assert.That(cache.InitializeCalls).IsEqualTo(1);

        cache.Clear();
        diagnostic.Execute(document, null, document.OwnerFamily);
        await Assert.That(cache.FactoryCalls).IsEqualTo(2);
    }

    private static FragileFamilyParametersDiagnostic CreateDiagnostic() =>
        new(NullLogger<FragileFamilyParametersDiagnostic>.Instance);

    private sealed class FakeTransactionCache : IRevitTransactionMemoryCache, IRevitTransactionMemoryCacheInitializer
    {
        private readonly Dictionary<object, object?> _values = [];

        public int FactoryCalls { get; private set; }

        public int Hits { get; private set; }

        public int InitializeCalls { get; private set; }

        public int DeinitializeCalls { get; private set; }

        public bool IsInitialized => true;

        public TItem? GetOrCreate<TItem>(object key, Func<TItem> factory)
        {
            if (_values.TryGetValue(key, out object? cached))
            {
                Hits++;
                return (TItem?)cached;
            }

            FactoryCalls++;
            TItem value = factory();
            _values[key] = value;
            return value;
        }

        public TItem? GetOrCreate<TItem, TState>(object key, TState state, Func<TState, TItem> factory)
        {
            if (_values.TryGetValue(key, out object? cached))
            {
                Hits++;
                return (TItem?)cached;
            }

            FactoryCalls++;
            TItem value = factory(state);
            _values[key] = value;
            return value;
        }

        public bool TryGetValue<TItem>(object key, out TItem? value)
        {
            if (_values.TryGetValue(key, out object? cached))
            {
                Hits++;
                value = (TItem?)cached;
                return true;
            }

            value = default;
            return false;
        }

        public void Initialize() => InitializeCalls++;

        public void Deinitialize() => DeinitializeCalls++;

        public void Clear() => _values.Clear();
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

    private static FamilyParameter AddNumberParameter(Document document, string name)
    {
        FamilyManager manager = document.FamilyManager;
#if IS2021
        return manager.AddParameter(name, BuiltInParameterGroup.PG_DATA, ParameterType.Number, false);
#else
        return manager.AddParameter(name, GroupTypeId.Data, SpecTypeId.Number, false);
#endif
    }

    private static FamilyParameter AddIntegerParameter(Document document, string name)
    {
        FamilyManager manager = document.FamilyManager;
#if IS2021
        return manager.AddParameter(name, BuiltInParameterGroup.PG_DATA, ParameterType.Integer, false);
#else
        return manager.AddParameter(name, GroupTypeId.Data, SpecTypeId.Int.Integer, false);
#endif
    }

    private static void LabelDimension(Document document, FamilyParameter parameter)
    {
        (View view, ReferenceArray references) = CreateDimensionReferences(document);

        Dimension dimension = document.FamilyCreate.NewDimension(
            view, Line.CreateBound(new XYZ(0, 0, 0), new XYZ(10, 0, 0)), references);
        dimension.FamilyLabel = parameter;
    }

    // The solid is bound to the reference planes, and a locked dimension holds the solid width.
    // The labeled dimension between the planes still drives the parameter, so every value except
    // the locked width pulls the bound face against the locked dimension and breaks the family.
    private static void OverConstrainWidth(Document document, FamilyParameter parameter)
    {
        View view = FindView(document);
        // The cut vector (0, 1, 0) gives the plane the normal X, so NewAlignment can bind a solid
        // face to it; the vector (1, 0, 0) used by the plain dimension helper gives the normal Y.
        ReferencePlane leftPlane = document.FamilyCreate.NewReferencePlane(
            new XYZ(0, 0, 0), new XYZ(0, 0, 10), new XYZ(0, 1, 0), view);
        ReferencePlane rightPlane = document.FamilyCreate.NewReferencePlane(
            new XYZ(10, 0, 0), new XYZ(10, 0, 10), new XYZ(0, 1, 0), view);
        Extrusion solid = CreateExtrusion(document);
        document.Regenerate();

        Face leftFace = FindSideFace(solid, 0);
        Face rightFace = FindSideFace(solid, 10);

        ReferenceArray faceReferences = new();
        faceReferences.Append(leftFace.Reference);
        faceReferences.Append(rightFace.Reference);
        Dimension faceDimension = document.FamilyCreate.NewDimension(
            view, Line.CreateBound(new XYZ(0, 0, 0), new XYZ(10, 0, 0)), faceReferences);
        faceDimension.IsLocked = true;

        document.FamilyCreate.NewAlignment(view, leftPlane.GetReference(), leftFace.Reference);
        document.FamilyCreate.NewAlignment(view, rightPlane.GetReference(), rightFace.Reference);

        ReferenceArray planeReferences = new();
        planeReferences.Append(leftPlane.GetReference());
        planeReferences.Append(rightPlane.GetReference());
        Dimension planeDimension = document.FamilyCreate.NewDimension(
            view, Line.CreateBound(new XYZ(0, 0, 0), new XYZ(10, 0, 0)), planeReferences);
        planeDimension.FamilyLabel = parameter;
    }

    private static Extrusion CreateExtrusion(Document document)
    {
        SketchPlane sketchPlane = SketchPlane.Create(
            document, Plane.CreateByNormalAndOrigin(XYZ.BasisZ, XYZ.Zero));
        CurveArray profile = new();
        profile.Append(Line.CreateBound(new XYZ(0, 0, 0), new XYZ(10, 0, 0)));
        profile.Append(Line.CreateBound(new XYZ(10, 0, 0), new XYZ(10, 5, 0)));
        profile.Append(Line.CreateBound(new XYZ(10, 5, 0), new XYZ(0, 5, 0)));
        profile.Append(Line.CreateBound(new XYZ(0, 5, 0), new XYZ(0, 0, 0)));
        CurveArrArray loops = new();
        loops.Append(profile);
        return document.FamilyCreate.NewExtrusion(true, loops, sketchPlane, 5);
    }

    private static Face FindSideFace(Extrusion solid, double x)
    {
        Options options = new() { ComputeReferences = true, DetailLevel = ViewDetailLevel.Fine };
        foreach (GeometryObject item in solid.get_Geometry(options))
        {
            if (item is not Solid body) continue;
            foreach (Face face in body.Faces)
            {
                if (face is PlanarFace planar
                    && Math.Abs(Math.Abs(planar.FaceNormal.X) - 1) < 1e-6
                    && Math.Abs(planar.Origin.X - x) < 1e-6)
                {
                    return face;
                }
            }
        }

        throw new InvalidOperationException($"The extrusion has no side face at x = {x}.");
    }

    private static (View View, ReferenceArray References) CreateDimensionReferences(Document document)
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
        return (view, references);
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

    private static FamilyType FindType(Document document, string name)
    {
        foreach (FamilyType type in document.FamilyManager.Types)
        {
            if (string.Equals(type.Name, name, StringComparison.Ordinal)) return type;
        }

        throw new InvalidOperationException($"No family type '{name}' was found.");
    }

    private static double ReadWidth(Document document, string typeName, FamilyParameter parameter) =>
        FindType(document, typeName).AsDouble(parameter)
        ?? throw new InvalidOperationException("The Width parameter has no value.");
}
