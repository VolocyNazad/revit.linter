using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.Localization;
using System.Windows.Threading;

namespace Revit.Linter.DiagnosticTriggersPresenter.ViewModels;

/// <summary>Presents one modeless request to confirm triggered diagnostic runs.</summary>
[GenerateLocalizedProperties]
internal sealed partial class TriggerPromptViewModel : ObservableObject
{
    private readonly TriggerPromptRequest _request;
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    public TriggerPromptViewModel(TriggerPromptRequest request)
    {
        _request = request;
        TriggerNames = request.GetTriggerNames();
        Message = GetLocalizedString("message_format", request.DocumentTitle);
        _request.Changed += Request_Changed;
    }

    /// <summary>Occurs when the user chooses an answer.</summary>
    public event Action<TriggerPromptChoice>? ChoiceSelected;

    /// <summary>Gets the prompt message.</summary>
    public string Message { get; }

    /// <summary>Gets the names of the triggers waiting for confirmation.</summary>
    public IReadOnlyList<string> TriggerNames { get; private set; }

    /// <summary>Gets whether the prompt offers the later choice.</summary>
    public bool AllowLater => _request.AllowLater;

    #region [Run] Command - Run the triggered checks now

    /// <summary>Confirms the triggered run.</summary>
    [RelayCommand]
    private void Run() => ChoiceSelected?.Invoke(TriggerPromptChoice.Run);

    #endregion

    #region [Later] Command - Ask again later

    /// <summary>Defers the prompt for the snooze duration.</summary>
    [RelayCommand]
    private void Later() => ChoiceSelected?.Invoke(TriggerPromptChoice.Later);

    #endregion

    #region [Skip] Command - Skip the triggered run

    /// <summary>Skips the triggered run.</summary>
    [RelayCommand]
    private void Skip() => ChoiceSelected?.Invoke(TriggerPromptChoice.Skip);

    #endregion

    private void Request_Changed(object? sender, EventArgs args)
    {
        void Apply()
        {
            TriggerNames = _request.GetTriggerNames();
            OnPropertyChanged(nameof(TriggerNames));
        }

        if (_dispatcher.CheckAccess()) Apply();
        else _ = _dispatcher.InvokeAsync(Apply);
    }
}
