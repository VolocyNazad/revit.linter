#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Localization;
using System.Globalization;
using System.Windows.Input;

namespace Revit.Linter.RunDiagnosticPresenter.DesignData;

/// <summary>Provides representative sample values for <see cref="Views.RunProgressView"/> in the XAML designer.</summary>
internal sealed class RunProgressDesignData
{
    private const string ResourceBaseName =
        "Revit.Linter.Localization.RunDiagnosticPresenter.ViewModels.RunProgressViewModel";

    /// <summary>Gets the localized window title.</summary>
    public string WindowTitle => Localized("window_title");

    /// <summary>Gets the sample line that names the checked document.</summary>
    public string DocumentText => string.Format(
        CultureInfo.CurrentCulture, Localized("checking_text"), "Sample project");

    /// <summary>Gets the sample check counter.</summary>
    public string ProgressText => string.Format(
        CultureInfo.CurrentCulture, Localized("progress_line"), 12, 61);

    /// <summary>Gets the sample check that runs next.</summary>
    public string CurrentCheckText => string.Format(
        CultureInfo.CurrentCulture, Localized("currentCheck_line"), "DOC001");

    /// <summary>Gets or sets the sample share of the run that has finished.</summary>
    public double ProgressPercent { get; set; } = 20;

    /// <summary>Gets the localized label of the stop button.</summary>
    public string CancelText => Localized("cancel_text");

    /// <summary>Gets the command of the stop button.</summary>
    public ICommand CancelCommand { get; } = new RelayCommand(() => { });

    private static string Localized(string key) => LocalizationResourceReader.GetString(ResourceBaseName, key);
}
