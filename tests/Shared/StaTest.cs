using System.Runtime.ExceptionServices;

namespace Revit.Linter.Testing;

/// <summary>Runs a test body on a dedicated STA thread, as WPF controls require.</summary>
internal static class StaTest
{
    /// <summary>Runs the action on a new STA thread and rethrows its exception on the caller.</summary>
    /// <param name="action">The test body to run.</param>
    public static void Run(Action action)
    {
        Exception? exception = null;
        Thread thread = new(() =>
        {
            try
            {
                action();
            }
            catch (Exception caught)
            {
                exception = caught;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (exception is not null)
            ExceptionDispatchInfo.Capture(exception).Throw();
    }
}
