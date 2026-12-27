using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.BatchCheckPresenter.Abstractions.Services;

namespace Revit.Linter.BatchCheckPresenter.Services;

/// <summary>Runs the batch-check steps on the Revit idle scheduler of the host.</summary>
internal sealed class RevitStepScheduler(IRevitIdlingScheduler idlingScheduler) : IRevitStepScheduler
{
    public Task RunAsync(Action action, CancellationToken cancellationToken = default)
        => idlingScheduler.RunAsync(_ => action(), cancellationToken);
}
