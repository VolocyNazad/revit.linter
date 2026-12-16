using System.Collections;
using System.Windows;
using System.Windows.Controls;

using Microsoft.Xaml.Behaviors;

using VolocyNazad.Wpf.DependencyProperties;

namespace Revit.Linter.Behaviors;

/// <summary>
/// Keeps a view-model list in step with the rows selected in a data grid.
/// </summary>
/// <remarks>
/// The grid exposes its selection only through the read-only <c>SelectedItems</c> collection,
/// which cannot be bound directly. The behavior copies the selected rows into <c>SelectedItems</c> on
/// every selection change and replaces the previous contents, so the list always describes the current
/// selection. A bound collection must be mutable; a null value leaves the behavior idle.
/// </remarks>
[GenerateDependencyProperty<IList>(
    "SelectedItems",
    IsNullable = true,
    OnChanged = nameof(OnSelectedItemsChanged),
    PropertyXmlDocumentation = "Gets or sets the mutable list that receives the rows currently selected in the grid.")]
public sealed partial class DataGridSelectedItemsBehavior : Behavior<DataGrid>
{
    /// <inheritdoc />
    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.SelectionChanged += OnSelectionChanged;
        SyncSelectedItems();
    }

    /// <inheritdoc />
    protected override void OnDetaching()
    {
        AssociatedObject.SelectionChanged -= OnSelectionChanged;
        base.OnDetaching();
    }

    private static void OnSelectedItemsChanged(DependencyObject source, DependencyPropertyChangedEventArgs args)
    {
        if (source is DataGridSelectedItemsBehavior behavior && behavior.AssociatedObject is not null)
            behavior.SyncSelectedItems();
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs args)
    {
        // Selectors inside the cells raise their own selection events through the same routed event.
        if (!ReferenceEquals(args.OriginalSource, AssociatedObject)) return;

        SyncSelectedItems();
    }

    private void SyncSelectedItems()
    {
        IList? target = SelectedItems;
        if (target is null || AssociatedObject is null) return;

        target.Clear();
        foreach (object item in AssociatedObject.SelectedItems)
            target.Add(item);
    }
}
