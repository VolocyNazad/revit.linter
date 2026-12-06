using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;

namespace Revit.Linter.PreviewFeaturesPresenter.Services;

/// <summary>Runs the batch-check steps on the Revit idle scheduler of the host.</summary>
internal sealed class RevitStepScheduler(IRevitIdlingScheduler idlingScheduler) : IRevitStepScheduler
{
    public Task RunAsync(Action action, CancellationToken cancellationToken = default)
        => idlingScheduler.RunAsync(_ => action(), cancellationToken);
}
