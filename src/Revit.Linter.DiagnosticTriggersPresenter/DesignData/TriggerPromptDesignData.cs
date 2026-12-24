#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using Revit.Linter.DiagnosticTriggersPresenter.ViewModels;

namespace Revit.Linter.DiagnosticTriggersPresenter.DesignData;

/// <summary>Supplies representative content for the trigger prompt window in the XAML designer.</summary>
public sealed class TriggerPromptDesignData
{
    /// <summary>Gets the sample prompt message.</summary>
    public string Message => TriggerPromptViewModel.Strings.FormatMessageFormat("Project.rvt");

    /// <summary>Gets the sample label above the trigger list.</summary>
    public string TriggersLabel => TriggerPromptViewModel.Strings.TriggersLabel;

    /// <summary>Gets the sample trigger names.</summary>
    public IReadOnlyList<string> TriggerNames => ["After save", "After synchronize"];

    /// <summary>Gets the sample label of the run button.</summary>
    public string RunText => TriggerPromptViewModel.Strings.RunText;

    /// <summary>Gets the sample label of the later button.</summary>
    public string LaterText => TriggerPromptViewModel.Strings.LaterText;

    /// <summary>Gets the sample label of the skip button.</summary>
    public string SkipText => TriggerPromptViewModel.Strings.SkipText;

    /// <summary>Gets whether the sample offers the later choice.</summary>
    public bool AllowLater => true;

    /// <summary>Gets the command that confirms the run.</summary>
    public ICommand RunCommand { get; } = new RelayCommand(static () => { });

    /// <summary>Gets the command that defers the prompt.</summary>
    public ICommand LaterCommand { get; } = new RelayCommand(static () => { });

    /// <summary>Gets the command that skips the run.</summary>
    public ICommand SkipCommand { get; } = new RelayCommand(static () => { });
}
