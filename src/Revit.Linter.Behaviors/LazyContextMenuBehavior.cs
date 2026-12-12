using System.Collections;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

using Microsoft.Xaml.Behaviors;

using VolocyNazad.Wpf.DependencyProperties;

namespace Revit.Linter.Behaviors;

/// <summary>Opens a context menu from a row property only when the button is clicked.</summary>
/// <remarks>
/// The menu is created on the first click rather than with every row. The item source is named by
/// <see cref="ItemsSourceMember"/> and read from the data context at click time, so a lazily built
/// list is not touched while the table scrolls.
/// </remarks>
[GenerateDependencyProperty<string>(
    "ItemsSourceMember",
    DefaultValueExpression = "string.Empty",
    PropertyXmlDocumentation = "Gets or sets the name of the data context property that supplies the menu items.")]
[GenerateDependencyProperty<Style>(
    "ItemContainerStyle",
    IsNullable = true,
    PropertyXmlDocumentation = "Gets or sets the style applied to every menu item.")]
[GenerateDependencyProperty<bool>(
    "OpenOnClick",
    DefaultValueExpression = "false",
    PropertyXmlDocumentation = "Gets or sets whether a click opens the menu instead of running the button command.")]
public sealed partial class LazyContextMenuBehavior : Behavior<Button>
{
    /// <inheritdoc />
    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.Click += OnClick;
        AssociatedObject.DataContextChanged += OnDataContextChanged;
    }

    /// <inheritdoc />
    protected override void OnDetaching()
    {
        AssociatedObject.Click -= OnClick;
        AssociatedObject.DataContextChanged -= OnDataContextChanged;
        base.OnDetaching();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        => AssociatedObject.ContextMenu = null;

    private void OnClick(object sender, RoutedEventArgs e)
    {
        if (!OpenOnClick || string.IsNullOrEmpty(ItemsSourceMember)) return;

        object? dataContext = AssociatedObject.DataContext;
        if (dataContext is null) return;

        PropertyInfo? property = dataContext.GetType().GetProperty(
            ItemsSourceMember,
            BindingFlags.Public | BindingFlags.Instance);
        if (property?.GetValue(dataContext) is not IEnumerable items) return;

        ContextMenu menu = new()
        {
            ItemContainerStyle = ItemContainerStyle,
            ItemsSource = items,
            Placement = PlacementMode.Bottom,
            PlacementTarget = AssociatedObject,
            StaysOpen = false,
        };

        AssociatedObject.ContextMenu = menu;
        menu.IsOpen = true;
    }
}
