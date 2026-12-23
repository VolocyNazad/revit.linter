using Revit.Linter.DiagnosticTriggers.Abstractions.Services;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Returns the current local system time.</summary>
public sealed class SystemTriggerClock : ITriggerClock
{
    /// <inheritdoc />
    public DateTimeOffset Now => DateTimeOffset.Now;
}
