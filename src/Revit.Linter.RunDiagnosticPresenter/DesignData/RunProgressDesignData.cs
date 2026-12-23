#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using Revit.Linter.RunDiagnosticPresenter.ViewModels;

namespace Revit.Linter.RunDiagnosticPresenter.DesignData;

/// <summary>Provides representative sample values for <see cref="Views.RunProgressView"/> in the XAML designer.</summary>
internal sealed class RunProgressDesignData
{
    /// <summary>Gets the localized window title.</summary>
    public string WindowTitle => RunProgressViewModel.Strings.WindowTitle;

    /// <summary>Gets the sample line that names the checked document.</summary>
    public string DocumentText => RunProgressViewModel.Strings.FormatCheckingText("Sample project");

    /// <summary>Gets the sample check counter.</summary>
    public string ProgressText => RunProgressViewModel.Strings.FormatProgressLine(12, 61);

    /// <summary>Gets the sample check that runs next.</summary>
    public string CurrentCheckText => RunProgressViewModel.Strings.FormatCurrentCheckLine("DOC001");

    /// <summary>Gets or sets the sample share of the run that has finished.</summary>
    public double ProgressPercent { get; set; } = 20;

    /// <summary>Gets the localized label of the stop button.</summary>
    public string CancelText => RunProgressViewModel.Strings.CancelText;

    /// <summary>Gets the command of the stop button.</summary>
    public ICommand CancelCommand { get; } = new RelayCommand(() => { });

}
