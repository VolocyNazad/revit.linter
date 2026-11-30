using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.DiagnosticListPresenter.Models;

/// <summary>Remembers whether the user opted into the checks that are still in preview.</summary>
[StoreFile("preview.yml")]
public sealed class PreviewSettings
{
    /// <summary>Gets or sets whether the preview checks are shown and allowed to run.</summary>
    public bool IsEnabled { get; set; }
}
