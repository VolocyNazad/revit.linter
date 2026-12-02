using Autodesk.Revit.DB;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.FragileFamilyParameters;

// Reads the error failures of a probe and clears everything it posted, so a rollback never reaches
// the user as a dialog.
internal sealed class FailureCollector : IFailuresPreprocessor
{
    private readonly List<string> _errors = [];

    public List<string> Errors => _errors;

    public int InvocationCount { get; private set; }

    public int WarningCount { get; private set; }

    public bool HasErrors => _errors.Count > 0;

    public string Message => string.Join(" / ", _errors);

    public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
    {
        InvocationCount++;
        foreach (FailureMessageAccessor message in
                 failuresAccessor.GetFailureMessages(FailureSeverity.Error))
        {
            string text;
            try
            {
                text = message.GetDescriptionText();
            }
            catch (Exception)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(text) && !_errors.Contains(text)) _errors.Add(text);
        }

        WarningCount += failuresAccessor.GetFailureMessages(FailureSeverity.Warning).Count;

        return FailureProcessingResult.ProceedWithRollBack;
    }
}
