using CommunityToolkit.Mvvm.ComponentModel;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;

namespace Revit.Linter.Presentation.ViewModels;

/// <summary>Shows one inline alert at a time from the alerts of one pane and lets the user switch between them.</summary>
public sealed class AlertQueueViewModel : ObservableObject
{
    private readonly IAlertService _alertService;
    private readonly AlertPlacement _placement;
    private int _currentIndex;
    private string? _currentId;
    private AlertViewModel? _currentAlert;

    /// <summary>Creates the alert queue of one pane.</summary>
    /// <param name="alertService">Provides the alerts of the add-in.</param>
    /// <param name="placement">The pane whose alerts the queue shows.</param>
    public AlertQueueViewModel(IAlertService alertService, AlertPlacement placement)
    {
        _alertService = alertService ?? throw new ArgumentNullException(nameof(alertService));
        _placement = placement;
    }

    /// <summary>Gets the alert shown now, or <see langword="null"/> when the pane has none.</summary>
    public AlertViewModel? CurrentAlert
    {
        get => _currentAlert;
        private set
        {
            if (SetProperty(ref _currentAlert, value)) OnPropertyChanged(nameof(HasAlerts));
        }
    }

    /// <summary>Gets whether the pane has an alert to show.</summary>
    public bool HasAlerts => CurrentAlert is not null;

    /// <summary>Reads the current alerts of the pane and keeps the current alert when it is still waiting.</summary>
    public void Refresh()
    {
        IReadOnlyList<Alert> alerts = _alertService.GetAlerts(_placement);
        if (alerts.Count == 0)
        {
            _currentId = null;
            _currentIndex = 0;
            CurrentAlert = null;
            return;
        }

        int index = _currentId is null ? 0 : IndexOf(alerts, _currentId);
        if (index < 0) index = Math.Min(_currentIndex, alerts.Count - 1);
        Show(alerts, index);
    }

    /// <summary>Shows the previous alert of the pane.</summary>
    public void MovePrevious()
    {
        if (_currentIndex <= 0) return;
        IReadOnlyList<Alert> alerts = _alertService.GetAlerts(_placement);
        if (alerts.Count == 0) return;
        Show(alerts, Math.Min(_currentIndex - 1, alerts.Count - 1));
    }

    /// <summary>Shows the next alert of the pane.</summary>
    public void MoveNext()
    {
        IReadOnlyList<Alert> alerts = _alertService.GetAlerts(_placement);
        if (alerts.Count == 0) return;
        Show(alerts, Math.Min(_currentIndex + 1, alerts.Count - 1));
    }

    private void Show(IReadOnlyList<Alert> alerts, int index)
    {
        _currentIndex = index;
        Alert current = alerts[index];
        _currentId = current.Id;
        string? counter = alerts.Count > 1 ? $"{index + 1} / {alerts.Count}" : null;
        CurrentAlert = new AlertViewModel(
            current,
            () => _alertService.Dismiss(current.Id),
            actionIndex => _alertService.InvokeAction(current.Id, actionIndex),
            counter,
            index > 0 ? MovePrevious : null,
            index < alerts.Count - 1 ? MoveNext : null);
    }

    private static int IndexOf(IReadOnlyList<Alert> alerts, string id)
    {
        for (int index = 0; index < alerts.Count; index++)
            if (string.Equals(alerts[index].Id, id, StringComparison.Ordinal)) return index;
        return -1;
    }
}
