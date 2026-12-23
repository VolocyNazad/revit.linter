#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using Revit.Linter.BatchCheckPresenter.ViewModels;

namespace Revit.Linter.BatchCheckPresenter.DesignData;

/// <summary>Supplies representative content for the batch-check window in the XAML designer.</summary>
public sealed class BatchCheckDesignData
{
    /// <summary>Gets the sample window title.</summary>
    public string WindowTitle => BatchCheckViewModel.Strings.WindowTitle;

    /// <summary>Gets the sample description of the batch check.</summary>
    public string Description => BatchCheckViewModel.Strings.Description;

    /// <summary>Gets the sample label of the add-files button.</summary>
    public string AddFilesText => BatchCheckViewModel.Strings.AddFilesText;

    /// <summary>Gets the sample label of the add-folder button.</summary>
    public string AddFolderText => BatchCheckViewModel.Strings.AddFolderText;

    /// <summary>Gets the sample label of the subfolder option.</summary>
    public string IncludeSubfoldersText =>
        BatchCheckViewModel.Strings.IncludeSubfoldersText;

    /// <summary>Gets or sets whether the sample includes subfolders.</summary>
    public bool IncludeSubfolders { get; set; }

    /// <summary>Gets whether the sample can add sources.</summary>
    public bool CanSelect => true;

    /// <summary>Gets the sample line that counts the sources.</summary>
    public string SourcesText => BatchCheckViewModel.Strings.FormatSourcesLine(4, 2);

    /// <summary>Gets the sample label of the start button.</summary>
    public string StartText => BatchCheckViewModel.Strings.StartText;

    /// <summary>Gets the command that adds files.</summary>
    public ICommand AddFilesCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that adds folders.</summary>
    public ICommand AddFolderCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that starts the batch.</summary>
    public ICommand StartCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the sample progress line.</summary>
    public string ProgressText => BatchCheckViewModel.Strings.FormatProgressLine(2, 4);

    /// <summary>Gets the sample summary line.</summary>
    public string SummaryText => BatchCheckViewModel.Strings.FormatSummaryLine(4, 4, 12, 1);

    /// <summary>Gets the sample export line.</summary>
    public string ExportText { get; set; } = string.Empty;

    /// <summary>Gets the sample files.</summary>
    public IReadOnlyList<FileSample> Files { get; } =
    [
        new FileSample(
            "Door.rfa",
            "Door.rfa",
            @"Families\Door.rfa",
            BatchCheckViewModel.Strings.FormatStatusCompleted(5)),
        new FileSample(
            "Window.rfa",
            "Window.rfa",
            @"Families\Window.rfa",
            BatchCheckViewModel.Strings.StatusPending),
        new FileSample(
            "Column.rfa",
            @"Columns\Column.rfa",
            @"Families\Columns\Column.rfa",
            BatchCheckViewModel.Strings.FormatStatusFailed("The family cannot be opened.")),
        new FileSample(
            "Beam.rfa",
            @"Beams\Beam.rfa",
            @"Families\Beams\Beam.rfa",
            BatchCheckViewModel.Strings.StatusSkippedAlreadyOpen),
    ];

    /// <summary>Gets the sample label of the cancel button.</summary>
    public string CancelText => BatchCheckViewModel.Strings.CancelText;

    /// <summary>Gets the sample label of the save button.</summary>
    public string SaveReportText => BatchCheckViewModel.Strings.SaveReportText;

    /// <summary>Gets the sample label of the close button.</summary>
    public string CloseText => BatchCheckViewModel.Strings.CloseText;

    /// <summary>Gets the command of the cancel button.</summary>
    public ICommand CancelCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command of the save button.</summary>
    public ICommand SaveReportCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command of the close button.</summary>
    public ICommand CloseCommand { get; } = new RelayCommand(() => { });

    /// <summary>A sample row of the file list.</summary>
    /// <param name="FileName">The file name.</param>
    /// <param name="DisplayName">The name shown in the list.</param>
    /// <param name="FilePath">The full path shown in the tooltip.</param>
    /// <param name="StatusText">The processing state.</param>
    public sealed record FileSample(string FileName, string DisplayName, string FilePath, string StatusText);
}
