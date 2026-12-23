using Autodesk.Revit.DB;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Builds the key that identifies one trigger for one document.</summary>
internal static class TriggerWorkKey
{
    /// <summary>Creates the coalescing key of a trigger and document pair.</summary>
    /// <param name="trigger">The compiled trigger.</param>
    /// <param name="document">The document the trigger applies to.</param>
    public static string Create(CompiledTrigger trigger, Document document) =>
        $"{trigger.Key}|{CreateDocument(document)}";

    /// <summary>Creates the key that identifies one document in prompt grouping and retries.</summary>
    /// <param name="document">The document.</param>
    public static string CreateDocument(Document document) =>
        string.IsNullOrWhiteSpace(document.PathName) ? document.Title : document.PathName;
}
