using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Revit.Linter.Behaviors;

/// <summary>Moves an onboarding highlight key to the first realized grid row that matches.</summary>
/// <remarks>
/// Only realized containers can carry an effect, so virtualized rows are evaluated when they load
/// and whenever the view changes. The key never names an observer; it only marks the row.
/// </remarks>
public static class FirstMatchRowHighlight
{
    /// <summary>
    /// Sets <paramref name="highlightKey"/> on the first realized row accepted by <paramref name="isMatch"/>
    /// and clears it from every other realized row.
    /// </summary>
    /// <param name="grid">The grid whose realized rows are evaluated in view order.</param>
    /// <param name="isMatch">Whether the row item is the highlight target.</param>
    /// <param name="highlightKey">The onboarding key to set on the matching row.</param>
    public static void Refresh(DataGrid grid, Func<object?, bool> isMatch, string highlightKey)
    {
        if (FindRowsPresenter(grid) is not { } presenter) return;

        DataGridRow? firstMatch = null;
        int firstMatchIndex = int.MaxValue;

        foreach (UIElement child in presenter.Children)
        {
            if (child is not DataGridRow row) continue;

            int index = grid.ItemContainerGenerator.IndexFromContainer(row);
            if (index < 0 || index >= firstMatchIndex || !isMatch(row.Item)) continue;

            firstMatch = row;
            firstMatchIndex = index;
        }

        foreach (UIElement child in presenter.Children)
        {
            if (child is not DataGridRow row) continue;

            OnboardingHighlight.SetKey(
                row,
                ReferenceEquals(row, firstMatch) ? highlightKey : null);
        }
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
