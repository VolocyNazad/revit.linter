using System.Windows;
using System.Windows.Controls.Primitives;

using Microsoft.Xaml.Behaviors;

using VolocyNazad.Wpf.DependencyProperties;

namespace Revit.Linter.Behaviors;

/// <summary>
/// Keeps a popup open while the toggle button that owns it is checked.
/// </summary>
/// <remarks>
/// The button state is the open state of the popup, so the tool bar button keeps its pressed look while
/// the popup is open. Closing the popup, including a click outside it, clears <c>IsChecked</c> so the
/// button returns to its resting look and accepts the next click. The behavior also places the popup
/// below the button.
/// </remarks>
[GenerateDependencyProperty<Popup>(
    "Popup",
    IsNullable = true,
    OnChanged = nameof(OnPopupChanged),
    PropertyXmlDocumentation = "Gets or sets the popup opened by the toggle button.")]
public sealed partial class PopupToggleBehavior : Behavior<ToggleButton>
{
    private Popup? _observedPopup;

    /// <inheritdoc />
    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.Checked += OnChecked;
        AssociatedObject.Unchecked += OnUnchecked;
        ObservePopup(Popup);
    }

    /// <inheritdoc />
    protected override void OnDetaching()
    {
        AssociatedObject.Checked -= OnChecked;
        AssociatedObject.Unchecked -= OnUnchecked;
        ObservePopup(null);
        base.OnDetaching();
    }

    private static void OnPopupChanged(DependencyObject source, DependencyPropertyChangedEventArgs args)
    {
        if (source is not PopupToggleBehavior behavior || behavior.AssociatedObject is null) return;
        behavior.ObservePopup(behavior.Popup);
    }

    private void ObservePopup(Popup? popup)
    {
        if (ReferenceEquals(_observedPopup, popup)) return;

        if (_observedPopup is not null)
        {
            _observedPopup.Opened -= OnPopupOpened;
            _observedPopup.Closed -= OnPopupClosed;
        }

        _observedPopup = popup;
        if (_observedPopup is null) return;

        _observedPopup.PlacementTarget = AssociatedObject;
        _observedPopup.Opened += OnPopupOpened;
        _observedPopup.Closed += OnPopupClosed;
        _observedPopup.IsOpen = AssociatedObject.IsChecked == true;
    }

    private void OnChecked(object sender, RoutedEventArgs e)
    {
        if (_observedPopup is not null) _observedPopup.IsOpen = true;
    }

    private void OnUnchecked(object sender, RoutedEventArgs e)
    {
        if (_observedPopup is not null) _observedPopup.IsOpen = false;
    }

    private void OnPopupOpened(object? sender, EventArgs e)
    {
        if (AssociatedObject.IsChecked != true) AssociatedObject.IsChecked = true;
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (AssociatedObject.IsChecked == true) AssociatedObject.IsChecked = false;
    }
}
