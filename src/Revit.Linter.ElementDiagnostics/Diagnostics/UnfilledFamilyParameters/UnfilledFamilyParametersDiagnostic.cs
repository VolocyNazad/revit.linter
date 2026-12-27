namespace Revit.Linter.ElementDiagnostics.Diagnostics.UnfilledFamilyParameters;

internal sealed class UnfilledFamilyParametersDiagnostic : IElementDiagnostic
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.UnfilledFamilyParameters;

    // Explicit loops avoid per-type Cast/Where/Select iterator and ToArray allocations in the family hot path.
    [System.Diagnostics.CodeAnalysis.SuppressMessage("SonarAnalyzer", "S3267",
        Justification = "Explicit loops avoid per-type LINQ iterator and array allocations.")]
    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        // Family types are not elements in a family document: the finding attaches to the
        // family itself and lists every type with unfilled text cells. Only text cells have
        // a recognizable "unfilled" state: a zero number is a legitimate value.
        // Text parameters are hoisted out of the per-type loop: the parameter scan below
        // runs once instead of once per family type.
        FamilyManager manager = document.FamilyManager;
        List<FamilyParameter> textParameters = [];
        foreach (FamilyParameter parameter in manager.Parameters)
        {
            if (parameter.StorageType == StorageType.String)
                textParameters.Add(parameter);
        }

        List<string> unfilled = [];
        foreach (FamilyType type in manager.Types)
        {
            if (IsDefault(type)) continue;
            List<string> names = new(textParameters.Count);
            foreach (FamilyParameter parameter in textParameters)
            {
                if (IsUnfilledText(type, parameter))
                    names.Add(parameter.Definition.Name);
            }

            if (names.Count > 0)
                unfilled.Add($"{type.Name}: {string.Join(", ", names)}");
        }
        return DiagnosticFeedbacks.Of(unfilled.Count == 0
            ? DiagnosticFeedback.Valid
            : new DiagnosticFeedback(
                DiagnosticVerdict.NotValid,
                new Dictionary<string, object> { ["details"] = string.Join("; ", unfilled) }));
    }

    private static bool IsUnfilledText(FamilyType type, FamilyParameter parameter)
    {
        if (parameter.StorageType != StorageType.String) return false;
        return string.IsNullOrWhiteSpace(type.AsString(parameter));
    }

    // The default type usually has no name and is not shown in the UI: it takes part in no check.
    private static bool IsDefault(FamilyType type) => string.IsNullOrWhiteSpace(type.Name);
}
