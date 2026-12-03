using CommunityToolkit.Mvvm.ComponentModel;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;
using System.IO;

namespace Revit.Linter.PreviewFeaturesPresenter.ViewModels;

/// <summary>Shows one selected file and how far the batch check has processed it.</summary>
internal sealed partial class BatchCheckFileViewModel(string filePath) : ObservableObject
{
    /// <summary>Gets the full path of the selected file.</summary>
    public string FilePath { get; } = filePath;

    /// <summary>Gets the file name shown in the list.</summary>
    public string FileName => Path.GetFileName(FilePath);

    /// <summary>Gets or sets the name the list shows; it adds the folder when two files share a file name.</summary>
    [ObservableProperty]
    public partial string DisplayName { get; set; } = Path.GetFileName(filePath);

    /// <summary>Gets or sets the processing state of the file.</summary>
    [ObservableProperty]
    public partial BatchCheckFileStatus Status { get; set; }

    /// <summary>Gets or sets the localized description of <see cref="Status"/>.</summary>
    [ObservableProperty]
    public partial string StatusText { get; set; } = string.Empty;

    /// <summary>Gets or sets the number of report rows the file contributed.</summary>
    [ObservableProperty]
    public partial int FindingCount { get; set; }

    /// <summary>Gets or sets the outcome of the file, or <see langword="null"/> until it is checked.</summary>
    public BatchCheckFileResult? Result { get; set; }
}
