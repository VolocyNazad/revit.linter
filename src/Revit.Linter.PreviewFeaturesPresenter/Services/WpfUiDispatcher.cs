using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;
using System.Windows;
using System.Windows.Threading;

namespace Revit.Linter.PreviewFeaturesPresenter.Services;

/// <summary>Runs user-interface updates on the WPF dispatcher of the add-in.</summary>
internal sealed class WpfUiDispatcher : IUiDispatcher
{
    public Task InvokeAsync(Action action)
    {
        Dispatcher dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        return dispatcher.CheckAccess() ? Run(action) : dispatcher.InvokeAsync(action).Task;
    }

    private static Task Run(Action action)
    {
        action();
        return Task.CompletedTask;
    }
}
