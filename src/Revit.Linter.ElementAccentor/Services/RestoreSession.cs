using Revit.Linter.ElementAccentor.Abstractions.Services;

namespace Revit.Linter.ElementAccentor.Services;

internal sealed class RestoreSession(Action restore) : IRestoreSession
{
    private readonly Lock _lock = new();

    /// <summary>A session that has nothing to restore.</summary>
    public static IRestoreSession Empty { get; } = new RestoreSession(static () => { });

    private Action? _restore = restore;

    public void Restore()
    {
        lock (_lock)
        {
            Action? restoreAction = _restore;
            if (restoreAction is null) return;

            restoreAction();
            _restore = null;
        }
    }

    public void Dispose() => Restore();
}
