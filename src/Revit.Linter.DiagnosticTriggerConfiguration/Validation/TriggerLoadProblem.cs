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
    IReadOnlyList<string>? Arguments = null)
{
    /// <summary>Creates a warning for a trigger that was skipped while the other triggers stay usable.</summary>
    /// <param name="triggerName">The trigger name, or <see langword="null"/> for a file-level warning.</param>
    /// <param name="message">The plain English problem description.</param>
    /// <param name="code">The stable problem code.</param>
    /// <param name="arguments">The values referenced by the problem, in message order.</param>
    /// <returns>The warning problem.</returns>
    public static TriggerLoadProblem Warning(
        string? triggerName,
        string message,
        TriggerProblemCode code = TriggerProblemCode.None,
        IReadOnlyList<string>? arguments = null) =>
        new(triggerName, message, false, Code: code, Arguments: arguments);

    /// <summary>Creates an error that prevents the file or the trigger from being used.</summary>
    /// <param name="triggerName">The trigger name, or <see langword="null"/> for a file-level problem.</param>
    /// <param name="message">The plain English problem description.</param>
    /// <param name="code">The stable problem code.</param>
    /// <param name="exception">The failure that caused the problem, or <see langword="null"/> for a validation problem.</param>
    /// <param name="arguments">The values referenced by the problem, in message order.</param>
    /// <returns>The error problem.</returns>
    public static TriggerLoadProblem Error(
        string? triggerName,
        string message,
        TriggerProblemCode code = TriggerProblemCode.None,
        Exception? exception = null,
        IReadOnlyList<string>? arguments = null) =>
        new(triggerName, message, true, exception, code, arguments);
}
