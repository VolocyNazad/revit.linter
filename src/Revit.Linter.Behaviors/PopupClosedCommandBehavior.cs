using System.Windows.Controls.Primitives;
using System.Windows.Input;

using Microsoft.Xaml.Behaviors;

using VolocyNazad.Wpf.DependencyProperties;

namespace Revit.Linter.Behaviors;

/// <summary>
/// Runs a command when a popup closes, including a close the user triggered by clicking outside it.
/// </summary>
/// <remarks>
/// A popup that closes itself does not write that state back through a two-way binding of
/// <see cref="Popup.IsOpen"/>, so a view model that keeps the open state never learns about the close.
/// The event is handled here instead of a view trigger because a popup is never loaded, and a plain
/// <c>EventTrigger</c> waits for the load of its source before it subscribes.
/// </remarks>
[GenerateDependencyProperty<ICommand>(
    "ClosedCommand",
    IsNullable = true,
    PropertyXmlDocumentation = "Gets or sets the command executed when the popup closes.")]
public sealed partial class PopupClosedCommandBehavior : Behavior<Popup>
{
    /// <inheritdoc />
    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.Closed += OnClosed;
    }

    /// <inheritdoc />
    protected override void OnDetaching()
    {
        AssociatedObject.Closed -= OnClosed;
        base.OnDetaching();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (ClosedCommand is null) return;

        ClosedCommand.Execute(null);
    }
}
