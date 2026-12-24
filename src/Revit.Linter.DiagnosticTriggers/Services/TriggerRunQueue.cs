using Autodesk.Revit.DB;
using Microsoft.Extensions.Logging;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Serializes triggered runs through the diagnostic run gate.</summary>
internal sealed class TriggerRunQueue(
    ITriggerContinuationScheduler idlingScheduler,
    IDiagnosticRunGate runGate,
    TriggerRunExecutor executor,
    ITriggerClock clock,
    Func<bool> isEnabled,
    ILogger<TriggerRunQueue> logger) : IDisposable
{
    private readonly Lock _sync = new();
    private readonly TriggerWorkQueue<TriggerWorkItem> _queue = new();
    private readonly CancellationTokenSource _lifetime = new();
    private bool _draining;
    private bool _disposed;

    /// <summary>Adds an occurrence to the queue unless the same trigger and document are already pending.</summary>
    /// <param name="key">The coalescing key of the trigger and document pair.</param>
    /// <param name="trigger">The trigger to run.</param>
    /// <param name="document">The document to check.</param>
    public void Enqueue(string key, CompiledTrigger trigger, Document document)
    {
        lock (_sync)
        {
            if (_disposed || !_queue.TryEnqueue(key, new TriggerWorkItem(key, trigger, document))) return;
            if (_draining) return;
            _draining = true;
        }

        _ = DrainAsync();
    }

    /// <summary>Removes every pending occurrence.</summary>
    public void Clear()
    {
        lock (_sync) _queue.Clear();
    }

    /// <summary>Stops the queue and cancels work that has not started.</summary>
    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            _queue.Clear();
        }

        _lifetime.Cancel();
        _lifetime.Dispose();
    }

    private async Task DrainAsync()
    {
        try
        {
            while (true)
            {
                TriggerWorkItem? item;
                lock (_sync)
                {
                    if (_disposed || _queue.Count == 0 || !isEnabled())
                    {
                        _draining = false;
                        return;
                    }

                    item = _queue.Peek();
                }

                if (item is null) continue;
                Task? gateReleased = null;
                await idlingScheduler.RunAsync(() =>
                {
                    bool stillPending;
                    lock (_sync)
                        stillPending = !_disposed && isEnabled() && ReferenceEquals(_queue.Peek(), item);
                    if (!stillPending) return;

                    TaskCompletionSource<bool> releaseSignal =
                        new(TaskCreationOptions.RunContinuationsAsynchronously);
                    EventHandler onReleased = (_, _) => releaseSignal.TrySetResult(true);
                    runGate.Released += onReleased;
                    IDisposable? runLease;
                    try
                    {
                        runLease = runGate.TryEnter();
                    }
                    catch
                    {
                        runGate.Released -= onReleased;
                        throw;
                    }
                    if (runLease is null)
                    {
                        gateReleased = WaitForGateReleaseAsync(
                            releaseSignal, onReleased, _lifetime.Token);
                        return;
                    }

                    runGate.Released -= onReleased;
                    using (runLease)
                    {
                        executor.Execute(item.Trigger, item.Document, clock.Now, skipOnDemand: false);
                        lock (_sync)
                        {
                            if (ReferenceEquals(_queue.Peek(), item)) _queue.CompleteFirst();
                        }
                    }
                }, _lifetime.Token);
                if (gateReleased is not null) await gateReleased.ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            lock (_sync) _draining = false;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The trigger run queue stopped unexpectedly");
            lock (_sync)
            {
                _queue.Clear();
                _draining = false;
            }
        }
    }

    private async Task WaitForGateReleaseAsync(
        TaskCompletionSource<bool> releaseSignal,
        EventHandler onReleased,
        CancellationToken cancellationToken)
    {
        try
        {
            using CancellationTokenRegistration registration =
                cancellationToken.Register(() => releaseSignal.TrySetCanceled(cancellationToken));
            await releaseSignal.Task.ConfigureAwait(false);
        }
        finally
        {
            runGate.Released -= onReleased;
        }
    }

    private sealed record TriggerWorkItem(
        string Key,
        CompiledTrigger Trigger,
        Document Document);
}
