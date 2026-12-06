namespace Revit.Linter.Testing;

/// <summary>Waits for a file watcher notification without hanging a test forever.</summary>
internal static class FileWatcherTest
{
    /// <summary>Waits for the task and fails when the notification takes longer than five seconds.</summary>
    /// <param name="task">The notification task.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    public static async Task WaitOrThrowAsync(Task task, CancellationToken cancellationToken)
    {
        if (task != await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(5), cancellationToken)))
            throw new TimeoutException("The notification was not received within the timeout.");
        await task;
    }
}
