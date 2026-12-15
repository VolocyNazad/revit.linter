using System.Reflection;

namespace Revit.Linter.ElementDiagnostics;

internal static class ElementDiagnosticIdCollector
{
    // Every built-in diagnostic carries the BuiltIn tag and, when the prefix of its code names a
    // discipline (SHRD, SYST, ARCH), the matching discipline tag. The document-kind tags follow and
    // mirror the document filter: a check that rejects family documents gets Project, one that only
    // accepts them gets Family, and a check that runs in both gets both tags.
    private static readonly string[] ProjectAndFamily = [DiagnosticTags.Project, DiagnosticTags.Family];

    public static readonly ElementDiagnosticId AnyConnectorsNotConnected = Create("SYST001", DiagnosticSeverity.Message, DiagnosticTags.Project);
    // SHRD001 and SHRD002 are project questions. In a family document a nested family or a family type is a
    // definition that a project can place or a Family Type parameter can select, and a type catalog keeps the
    // types outside the family file, so "no instance" does not mean "not used".
    public static readonly ElementDiagnosticId FamilyUnused = Create("SHRD001", DiagnosticSeverity.Message, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId FamilySymbolUnused = Create("SHRD002", DiagnosticSeverity.Message, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId FamilyInstanceMirrored = Create("SHRD003", DiagnosticSeverity.Warning, ProjectAndFamily);
    public static readonly ElementDiagnosticId ViewUnplaced = Create("SHRD004", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId WallTopOffsetUnconnected = Create("SHRD005", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId LocationLineElementWithTolerantCoordinates = Create("SHRD006", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId LocationLineElementWithTolerantLength = Create("SHRD007", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId LevelHeightIsTolerant = Create("SHRD008", DiagnosticSeverity.Warning, DiagnosticTags.Project);
#if AFTER2022
    public static readonly ElementDiagnosticId FloorWithTolerantSketchCoordinates = Create("SHRD009", DiagnosticSeverity.Warning, DiagnosticTags.Project);
#endif
    public static readonly ElementDiagnosticId FamilyInstanceElevationIsTolerant = Create("SHRD0010", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId ParameterElementUnused = Create("SHRD0011", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId FamilyInstanceLevelIsNearest = Create("SHRD0012", DiagnosticSeverity.Message, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId ModelCurveExists = Create("SHRD0013", DiagnosticSeverity.Message, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId DetailCurveExists = Create("SHRD0014", DiagnosticSeverity.Message, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId TextNoteExists = Create("SHRD0015", DiagnosticSeverity.Message, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId ImportInstanceExists = Create("SHRD0016", DiagnosticSeverity.Message, ProjectAndFamily);
    public static readonly ElementDiagnosticId RoomUnplaced = Create("ARCH001", DiagnosticSeverity.Error, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId RoomNotEnclosed = Create("ARCH002", DiagnosticSeverity.Error, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId RoomIsRedundant = Create("ARCH003", DiagnosticSeverity.Error, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId WallHeightIsTolerant = Create("ARCH004", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId WallWithMultipleLayers = Create("ARCH005", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId SheetEmpty = Create("SHRD0017", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId ViewOnSheetWithoutTemplate = Create("SHRD0018", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId SheetWithoutTitleBlock = Create("SHRD0019", DiagnosticSeverity.Error, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId SheetWithMultipleTitleBlocks = Create("SHRD0020", DiagnosticSeverity.Error, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId GroupNested = Create("SHRD0021", DiagnosticSeverity.Warning, ProjectAndFamily);
    public static readonly ElementDiagnosticId MaterialUnused = Create("SHRD0022", DiagnosticSeverity.Message, ProjectAndFamily);
    public static readonly ElementDiagnosticId ProfileFamilySymbolUnused = Create("SHRD0023", DiagnosticSeverity.Message, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId ReferencePlaneUnused = Create("SHRD0024", DiagnosticSeverity.Message, DiagnosticTags.Family);
    public static readonly ElementDiagnosticId UnfilledFamilyParameters = Create("SHRD0025", DiagnosticSeverity.Message, DiagnosticTags.Family);
    public static readonly ElementDiagnosticId DuplicateFamilyTypes = Create("SHRD0026", DiagnosticSeverity.Warning, DiagnosticTags.Family);
    public static readonly ElementDiagnosticId GroupExists = Create("SHRD0027", DiagnosticSeverity.Message, ProjectAndFamily);
    public static readonly ElementDiagnosticId DuplicateFamilySymbols = Create("SHRD0028", DiagnosticSeverity.Warning, ProjectAndFamily);
    public static readonly ElementDiagnosticId ReferenceLineUnused = Create("SHRD0029", DiagnosticSeverity.Message, DiagnosticTags.Family);
    public static readonly ElementDiagnosticId PurgeableElementUnused = Create("RVT003", DiagnosticSeverity.Message, ProjectAndFamily);
    public static readonly ElementDiagnosticId AssociatedArray = Create("SHRD0031", DiagnosticSeverity.Warning, ProjectAndFamily);
    public static readonly ElementDiagnosticId LargeArray = Create("SHRD0032", DiagnosticSeverity.Warning, ProjectAndFamily);
    public static readonly ElementDiagnosticId ArrayWithFormula = Create("SHRD0033", DiagnosticSeverity.Warning, ProjectAndFamily);
    public static readonly ElementDiagnosticId LargeRadialArray = Create("SHRD0034", DiagnosticSeverity.Warning, ProjectAndFamily);
    public static readonly ElementDiagnosticId LevelNotPinned = Create("SHRD0035", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId GridNotPinned = Create("SHRD0036", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId RevitLinkNotPinned = Create("SHRD0037", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId DuplicateMaterial = Create("SHRD0038", DiagnosticSeverity.Message, ProjectAndFamily);
    public static readonly ElementDiagnosticId UnusedAppearanceAsset = Create("SHRD0039", DiagnosticSeverity.Message, ProjectAndFamily);
    public static readonly ElementDiagnosticId RenderAppearanceForShading = Create("SHRD0040", DiagnosticSeverity.Message, ProjectAndFamily);
    public static readonly ElementDiagnosticId ViewHasHiddenElements = Create("SHRD0041", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId LinkOnSharedWorkset = Create("SHRD0042", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    // Probes change the family and rebuild its geometry, so the check runs only when the user
    // starts the checks and never during a live refresh. The result is a report about the parameter
    // values, not a defect, so it is a message. The search does not find every fragile case yet, so
    // the check is a preview check as well: an unfinished search must not pass for a complete answer.
    public static readonly ElementDiagnosticId FragileFamilyParameters =
        CreatePreviewOnDemand("SHRD0043", DiagnosticSeverity.Message, DiagnosticTags.Family);
    public static readonly ElementDiagnosticId DuplicateParameterNames = Create("SHRD0044", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly ElementDiagnosticId UnsharedFamilyParameters = Create("SHRD0045", DiagnosticSeverity.Message, DiagnosticTags.Family);

    private static readonly Lazy<IReadOnlyList<ElementDiagnosticId>> _allDiagnosticIds =
        new(typeof(ElementDiagnosticIdCollector)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(ElementDiagnosticId))
            .Select(field => (ElementDiagnosticId)field.GetValue(null)!).Where(i => i is not null)
            .ToList);

    internal static IReadOnlyList<ElementDiagnosticId> GetAllDiagnosticIds() => _allDiagnosticIds.Value;

    /// <summary>Creates the identity of a built-in element check that is still in preview.</summary>
    /// <param name="code">The stable diagnostic code.</param>
    /// <param name="severity">The default severity.</param>
    /// <param name="systemTags">The applicability tags the check declares.</param>
    /// <returns>The identity with the preview flag set and the derived preview tag.</returns>
    internal static ElementDiagnosticId CreatePreview(
        string code, DiagnosticSeverity severity, params string[] systemTags) =>
        Create(code, severity, isActive: true, isPreview: true, runsOnDemand: false, systemTags);

    /// <summary>Creates the identity of a preview element check that runs only on an explicit request.</summary>
    /// <param name="code">The stable diagnostic code.</param>
    /// <param name="severity">The default severity.</param>
    /// <param name="systemTags">The applicability tags the check declares.</param>
    /// <returns>The identity with the preview flag set, the derived preview tag and the on-demand run.</returns>
    internal static ElementDiagnosticId CreatePreviewOnDemand(
        string code, DiagnosticSeverity severity, params string[] systemTags) =>
        Create(code, severity, isActive: true, isPreview: true, runsOnDemand: true, systemTags);

    private static ElementDiagnosticId Create(string code, DiagnosticSeverity severity, params string[] systemTags) =>
        Create(code, severity, isActive: true, isPreview: false, runsOnDemand: false, systemTags);

    private static ElementDiagnosticId Create(
        string code, DiagnosticSeverity severity,
        bool isActive, bool isPreview, bool runsOnDemand, string[] systemTags)
    {
        List<string> tags = [DiagnosticTags.BuiltIn];
        if (DiagnosticTags.DisciplineForCode(code) is { } discipline) tags.Add(discipline);
        tags.AddRange(systemTags);

        return new(
            code,
            ElementDiagnosticLocalizations.GetString($"{code}_description"),
            ElementDiagnosticLocalizations.GetString($"{code}_message"),
            severity,
            isActive,
            false,
            string.Empty,
            systemTags: tags,
            isPreview: isPreview,
            runsOnDemand: runsOnDemand);
    }
}
