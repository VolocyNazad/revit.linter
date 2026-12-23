#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using Revit.Linter.RunDiagnosticPresenter.ViewModels;

namespace Revit.Linter.RunDiagnosticPresenter.DesignData;

/// <summary>Provides representative sample values for <see cref="Views.RunDiagnosticView"/> in the XAML designer.</summary>
internal sealed class RunDiagnosticDesignData
{
    /// <summary>Gets the localized pause button text for the current state.</summary>
    public string PauseToggleTitle => RunDiagnosticViewModel.Strings.PauseTitle;

    /// <summary>Gets the localized pause button tooltip description for the current state.</summary>
    public string PauseToggleDescription => RunDiagnosticViewModel.Strings.PauseDescription;

    /// <summary>Gets or sets whether the report list keeps its rows while the document changes.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Gets the localized run button text.</summary>
    public string RunTitle => RunDiagnosticViewModel.Strings.RunTitle;

    /// <summary>Gets the localized run tooltip description.</summary>
    public string RunDescription => RunDiagnosticViewModel.Strings.RunDescription;

    /// <summary>Gets the localized duration of the most recent diagnostic run.</summary>
    public string DiagnosticTime => RunDiagnosticViewModel.Strings.FormatDiagnosticDurationText(1.35);

    /// <summary>Gets the localized active-view option text.</summary>
    public string OnActiveViewText => RunDiagnosticViewModel.Strings.OnActiveViewText;

    /// <summary>Gets the localized active-view option tooltip description.</summary>
    public string OnActiveViewDescription => RunDiagnosticViewModel.Strings.OnActiveViewDescription;

    /// <summary>Gets or sets whether the batch-check button is offered.</summary>
    public bool IsBatchCheckAvailable { get; set; } = true;

    /// <summary>Gets the localized batch-check button text.</summary>
    public string BatchCheckTitle => RunDiagnosticViewModel.Strings.BatchCheckTitle;

    /// <summary>Gets the localized batch-check tooltip description.</summary>
    public string BatchCheckDescription => RunDiagnosticViewModel.Strings.BatchCheckDescription;

    /// <summary>Gets or sets whether diagnostics are restricted to the active view.</summary>
    public bool OnActiveViewMode { get; set; }

    /// <summary>Gets the command that initializes the view when it is loaded.</summary>
    public ICommand InitializeCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that runs the enabled diagnostics.</summary>
    public ICommand RunDiagnosticCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the batch check of family files.</summary>
    public ICommand OpenBatchCheckCommand { get; } = new RelayCommand(() => { });

}
