using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.DiagnosticTriggersPresenter.ViewModels;

/// <summary>Filters the trigger table by the active or inactive state of a trigger.</summary>
internal sealed class TriggerStateFilterViewModel(bool isActive, bool value, int count)
    : FilterViewModel<TriggerItemViewModel, bool>(
        isActive,
        value,
        count,
        item => item.IsActive == value,
        () => value ? TriggerListViewModel.Strings.FilterActiveText : TriggerListViewModel.Strings.FilterInactiveText,
        key: value ? ActiveKey : InactiveKey)
{
    /// <summary>The filter key of active triggers.</summary>
    public const string ActiveKey = "active";

    /// <summary>The filter key of inactive triggers.</summary>
    public const string InactiveKey = "inactive";
}
