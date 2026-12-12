using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

using Microsoft.Xaml.Behaviors;

namespace Revit.Linter.Behaviors;

/// <summary>Makes the rows presenter of a data grid reuse its row containers.</summary>
/// <remarks>
/// The virtualization mode set on the <see cref="DataGrid"/> does not reach the internal
/// <see cref="DataGridRowsPresenter"/> in WPF, so the panel keeps the standard mode and a long scroll
/// keeps creating row containers. The behavior sets the mode on the presenter itself.
/// </remarks>
public sealed class DataGridRowsRecyclingBehavior : Behavior<DataGrid>
{
    /// <inheritdoc />
    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.Loaded += OnLoaded;
        if (AssociatedObject.IsLoaded)
            ApplyRecycling();
    }

    /// <inheritdoc />
    protected override void OnDetaching()
    {
        AssociatedObject.Loaded -= OnLoaded;
        base.OnDetaching();
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => ApplyRecycling();

    private void ApplyRecycling()
    {
        DataGridRowsPresenter? presenter = FindRowsPresenter(AssociatedObject);
        if (presenter is null) return;

        VirtualizingPanel.SetVirtualizationMode(presenter, VirtualizationMode.Recycling);
        VirtualizingPanel.SetIsVirtualizing(presenter, true);
    }

    private static DataGridRowsPresenter? FindRowsPresenter(DependencyObject parent)
    {
        int childCount = VisualTreeHelper.GetChildrenCount(parent);
        for (int index = 0; index < childCount; index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);
            if (child is DataGridRowsPresenter presenter) return presenter;
            if (FindRowsPresenter(child) is { } nested) return nested;
        }

        return null;
    }
}
