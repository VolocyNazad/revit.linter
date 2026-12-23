using Revit.Linter.Diagnostic.Abstractions.Services;

namespace Revit.Linter.Diagnostic.Services;

/// <summary>Default thread-safe diagnostic run gate.</summary>
public sealed class DiagnosticRunGate : IDiagnosticRunGate
{
    private readonly Lock _sync = new();
    private int _owners;

    /// <inheritdoc />
    public bool IsBusy
    {
        get
        {
            lock (_sync) return _owners > 0;
        }
    }

    /// <inheritdoc />
    public IDisposable Enter()
    {
        lock (_sync)
        {
            _owners++;
            return new Lease(this);
        }
    }

    /// <inheritdoc />
    public IDisposable? TryEnter()
    {
        lock (_sync)
        {
            if (_owners > 0) return null;
            _owners = 1;
            return new Lease(this);
        }
    }

    private void Release()
    {
        lock (_sync)
        {
            if (_owners > 0) _owners--;
        }
    }

    private sealed class Lease(DiagnosticRunGate owner) : IDisposable
    {
        private DiagnosticRunGate? _owner = owner;

        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.Release();
    }
}
