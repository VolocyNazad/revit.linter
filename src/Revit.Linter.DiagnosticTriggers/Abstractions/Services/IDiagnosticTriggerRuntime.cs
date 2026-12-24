namespace Revit.Linter.DiagnosticTriggers.Abstractions.Services;

/// <summary>Starts and stops the runtime that fires the configured diagnostic triggers.</summary>
public interface IDiagnosticTriggerRuntime : IDisposable
{
    /// <summary>Starts watching configuration and document events.</summary>
    void Start();
}
