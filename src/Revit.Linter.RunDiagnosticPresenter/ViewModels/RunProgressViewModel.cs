using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Localization;

namespace Revit.Linter.RunDiagnosticPresenter.ViewModels;

/// <summary>Shows how far a diagnostic run has come and lets the user stop it between checks.</summary>
/// <remarks>
/// The view model is owned by one run: a new instance is created for every run, and the window closes when the
/// run ends. "Stop" asks the run to finish the check it is running; the report then keeps what that check and
/// the previous ones found.
/// </remarks>
[GenerateLocalizedProperties]
internal sealed partial class RunProgressViewModel : ObservableObject
{
    private readonly string _documentTitle;
    private readonly Action _cancel;

    /// <summary>Initializes the progress of one run.</summary>
    /// <param name="documentTitle">The title of the document being checked.</param>
    /// <param name="cancel">Requests the run to stop after the current check.</param>
    public RunProgressViewModel(string documentTitle, Action cancel)
    {
        _documentTitle = documentTitle;
        _cancel = cancel;
        CurrentCheckText = CollectingText;
        CanCancel = true;
    }

    /// <summary>Gets the line that names the document being checked.</summary>
    public string DocumentText => GetLocalizedString("checking_text", _documentTitle);

    /// <summary>Gets or sets the line that counts the finished checks.</summary>
    [ObservableProperty]
    public partial string ProgressText { get; set; } = string.Empty;

    /// <summary>Gets or sets the check that runs now or comes next.</summary>
    [ObservableProperty]
    public partial string CurrentCheckText { get; set; }

    /// <summary>Gets or sets how much of the run has finished, as a percentage.</summary>
    [ObservableProperty]
    public partial double ProgressPercent { get; set; }

    /// <summary>Gets or sets whether the user can still stop the run.</summary>
    [ObservableProperty]
    public partial bool CanCancel { get; set; }
    partial void OnCanCancelChanged(bool value) => CancelCommand.NotifyCanExecuteChanged();

    /// <summary>Gets or sets whether the user already asked to stop the run.</summary>
    [ObservableProperty]
    public partial bool IsCancelling { get; set; }

    /// <summary>Updates the counters and the check that runs next.</summary>
    /// <param name="progress">The progress of the run.</param>
    public void Update(DiagnosticRunProgress progress)
    {
        if (IsCancelling) return;

        ProgressPercent = progress.Fraction * 100d;
        ProgressText = GetLocalizedString("progress_line", progress.CompletedChecks, progress.TotalChecks);
        if (progress.IsComplete) CanCancel = false;
        CurrentCheckText = progress switch
        {
            { IsComplete: true } => string.Empty,
            { CurrentStepTotal: > 0, NextDiagnosticCode: { } code } =>
                GetLocalizedString(
                    "currentCheckProgress_line",
                    code,
                    progress.CurrentStepCompleted,
                    progress.CurrentStepTotal),
            { NextDiagnosticCode: { } code } => GetLocalizedString("currentCheck_line", code),
            _ => CollectingText,
        };
    }

    #region [Cancel] Command - Cancel

    /// <summary>Stops the run after the check that is running now.</summary>
    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel()
    {
        IsCancelling = true;
        CanCancel = false;
        ProgressText = CancellingText;
        CurrentCheckText = string.Empty;
        _cancel();
    }

    #endregion
}
