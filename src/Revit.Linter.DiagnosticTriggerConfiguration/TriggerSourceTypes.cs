namespace Revit.Linter.DiagnosticTriggerConfiguration;

/// <summary>Holds the configuration type names of the trigger sources.</summary>
public static class TriggerSourceTypes
{
    /// <summary>The local time schedule source.</summary>
    public const string Time = "time";

    /// <summary>The document-saved source.</summary>
    public const string DocumentSaved = "documentSaved";

    /// <summary>The document-synchronized source.</summary>
    public const string DocumentSynchronized = "documentSynchronized";

    /// <summary>The document-closing source.</summary>
    public const string DocumentClosing = "documentClosing";

    /// <summary>The document-opened source.</summary>
    public const string DocumentOpened = "documentOpened";
}
