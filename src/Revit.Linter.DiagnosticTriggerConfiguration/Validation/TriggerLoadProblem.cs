namespace Revit.Linter.DiagnosticTriggerConfiguration.Validation;

/// <summary>Describes one problem found while loading the trigger configuration file.</summary>
/// <param name="TriggerName">The trigger name, or <see langword="null"/> for a file-level problem.</param>
/// <param name="Message">The plain English problem description used in logs and legacy callers.</param>
/// <param name="IsError">Whether the problem prevents the file or a trigger from being used.</param>
/// <param name="Exception">The failure that caused the problem, or <see langword="null"/> for a validation problem.</param>
/// <param name="Code">The stable problem code used by the host to format the message in the user's language.</param>
/// <param name="Arguments">The values referenced by the problem, in the order the message expects them.</param>
public sealed record TriggerLoadProblem(
    string? TriggerName,
    string Message,
    bool IsError,
    Exception? Exception = null,
    TriggerProblemCode Code = TriggerProblemCode.None,
    IReadOnlyList<string>? Arguments = null);
