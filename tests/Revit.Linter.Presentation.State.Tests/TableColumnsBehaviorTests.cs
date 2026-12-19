using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;
using Revit.Linter.Presentation.ViewModels;
using Revit.Linter.Testing;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.Presentation.Tests;

/// <summary>
/// Covers the attached properties that apply the saved column state to a real table: a table without
/// saved widths keeps the widths it declares, a saved width is applied, a finished header drag stores
/// the width the user chose, and a table whose columns no longer fit scrolls instead of squeezing a
/// column below the width the user chose.
/// </summary>
public sealed class TableColumnsBehaviorTests
{
    [Fact]
    public void A_table_opens_with_the_saved_width_and_stores_a_dragged_width()
    {
        StaTest.Run(() =>
        {
            using TableColumnsFixture fixture = new((TableColumnKeys.Code, 180));
            (DataGrid grid, DataGridTemplateColumn code, _, _) = CreateGrid(fixture.ViewModel);

            Assert.True(code.Width.IsAbsolute);
            Assert.Equal(180d, code.Width.Value);

            code.Width = new DataGridLength(260);
            grid.RaiseEvent(new DragCompletedEventArgs(0, 0, canceled: false)
            {
                RoutedEvent = Thumb.DragCompletedEvent,
            });

            Assert.Equal(260d, fixture.Service.GetWidth(TableColumnIds.Diagnostics, TableColumnKeys.Code));
        });
    }

    [Fact]
    public void A_drag_of_another_column_does_not_store_the_filled_width()
    {
        StaTest.Run(() =>
        {
            using TableColumnsFixture fixture = new();
            (DataGrid grid, DataGridTemplateColumn code, DataGridTemplateColumn description, _) =
                CreateGrid(fixture.ViewModel);

            Layout(grid, width: 800);
            Assert.True(description.ActualWidth > 200, $"description actual width: {description.ActualWidth}");

            // The header's left grip resizes the previous column, so the event does not name Code.
            code.Width = new DataGridLength(300);
            grid.RaiseEvent(new DragCompletedEventArgs(0, 0, canceled: false)
            {
                RoutedEvent = Thumb.DragCompletedEvent,
            });

            Assert.Equal(300d, fixture.Service.GetWidth(TableColumnIds.Diagnostics, TableColumnKeys.Code));
            Assert.Null(fixture.Service.GetWidth(TableColumnIds.Diagnostics, TableColumnKeys.Description));
        });
    }

    [Fact]
    public void Resetting_the_table_view_restores_hidden_columns_and_declared_widths()
    {
        StaTest.Run(() =>
        {
            using TableColumnsFixture fixture = new((TableColumnKeys.Code, 180));
            fixture.Service.SetVisibility(TableColumnIds.Diagnostics, TableColumnKeys.Tags, isVisible: false);
            (DataGrid _, DataGridTemplateColumn code, DataGridTemplateColumn description, DataGridTemplateColumn tags) =
                CreateGrid(fixture.ViewModel);

            Assert.Equal(180d, code.Width.Value);
            Assert.Equal(Visibility.Collapsed, tags.Visibility);

            fixture.Service.ResetView(TableColumnIds.Diagnostics);

            Assert.Equal(Visibility.Visible, tags.Visibility);
            Assert.True(code.Width.IsAuto, $"code width unit: {code.Width.UnitType}");
            Assert.True(description.Width.IsStar, $"description width unit: {description.Width.UnitType}");
            Assert.True(tags.Width.IsAuto, $"tags width unit: {tags.Width.UnitType}");
        });
    }

    [Fact]
    public void A_table_without_saved_widths_keeps_the_widths_it_declares()
    {
        StaTest.Run(() =>
        {
            using TableColumnsFixture fixture = new();
            (DataGrid _, DataGridTemplateColumn code, DataGridTemplateColumn description, _) = CreateGrid(fixture.ViewModel);

            Assert.True(code.Width.IsAuto);
            Assert.True(description.Width.IsStar);
        });
    }

    [Fact]
    public void A_table_wider_than_its_columns_scrolls_instead_of_squeezing_them()
    {
        StaTest.Run(() =>
        {
            using TableColumnsFixture fixture = new(
                (TableColumnKeys.Description, 500),
                (TableColumnKeys.Tags, 300));

            (DataGrid grid, _, DataGridTemplateColumn description, DataGridTemplateColumn tags) = CreateGrid(fixture.ViewModel);

            // The columns need 76 + 500 + 300 pixels, which no longer fit into 800.
            Layout(grid, width: 800);

            Assert.True(description.Width.IsAbsolute, $"description width unit: {description.Width.UnitType}");
            Assert.True(description.Width.Value >= 500, $"description width: {description.Width.Value}");
            Assert.True(description.ActualWidth >= 500, $"description actual width: {description.ActualWidth}");
            Assert.True(tags.Width.IsAbsolute, $"tags width unit: {tags.Width.UnitType}");
            Assert.Equal(300d, tags.Width.Value);
            Assert.True(tags.ActualWidth >= 300, $"tags actual width: {tags.ActualWidth}");

            ScrollViewer viewer = FindScrollViewer(grid);
            Assert.True(
                viewer.ScrollableWidth > 0,
                $"scrollable width: {viewer.ScrollableWidth}, extent: {viewer.ExtentWidth}, viewport: {viewer.ViewportWidth}");
            Assert.Equal(Visibility.Visible, viewer.ComputedHorizontalScrollBarVisibility);
        });
    }

    [Fact]
    public void The_stretching_column_takes_the_room_the_other_columns_leave()
    {
        StaTest.Run(() =>
        {
            using TableColumnsFixture fixture = new((TableColumnKeys.Tags, 300));
            (DataGrid grid, _, DataGridTemplateColumn description, _) = CreateGrid(fixture.ViewModel);

            Layout(grid, width: 1000);

            Assert.True(description.Width.IsAbsolute);
            Assert.True(description.ActualWidth >= 600, $"description actual width: {description.ActualWidth}");
        });
    }

    [Fact]
    public void Narrowing_the_table_scrolls_instead_of_squeezing_the_columns()
    {
        StaTest.Run(() =>
        {
            using TableColumnsFixture fixture = new(
                (TableColumnKeys.Description, 500),
                (TableColumnKeys.Tags, 300));

            (DataGrid grid, _, DataGridTemplateColumn description, DataGridTemplateColumn tags) = CreateGrid(fixture.ViewModel);

            Border host = Layout(grid, width: 1000);
            Assert.Equal(500d, description.ActualWidth);
            Assert.Equal(0d, FindScrollViewer(grid).ScrollableWidth);

            Resize(host, width: 700);

            Assert.True(description.ActualWidth >= 500, $"description actual width: {description.ActualWidth}");
            Assert.True(tags.ActualWidth >= 300, $"tags actual width: {tags.ActualWidth}");
            ScrollViewer viewer = FindScrollViewer(grid);
            Assert.True(viewer.ScrollableWidth > 0, $"scrollable width: {viewer.ScrollableWidth}");
        });
    }

    [Fact]
    public void Shrinking_the_stretching_column_keeps_its_width()
    {
        StaTest.Run(() =>
        {
            using TableColumnsFixture fixture = new();
            (DataGrid grid, _, DataGridTemplateColumn description, _) = CreateGrid(fixture.ViewModel);

            Border host = Layout(grid, width: 800);
            Assert.True(description.ActualWidth > 200, $"description actual width: {description.ActualWidth}");

            description.Width = new DataGridLength(300);
            grid.RaiseEvent(new DragCompletedEventArgs(0, 0, canceled: false)
            {
                RoutedEvent = Thumb.DragCompletedEvent,
            });
            Settle(host);

            Assert.Equal(300d, fixture.Service.GetWidth(TableColumnIds.Diagnostics, TableColumnKeys.Description));
            Assert.Equal(300d, description.ActualWidth);
        });
    }

    [Fact]
    public void Changing_another_column_does_not_move_the_stretching_column()
    {
        StaTest.Run(() =>
        {
            using TableColumnsFixture fixture = new();
            (DataGrid grid, DataGridTemplateColumn code, DataGridTemplateColumn description, _) =
                CreateGrid(fixture.ViewModel);

            Border host = Layout(grid, width: 800);
            double filled = description.ActualWidth;
            Assert.True(filled > 200, $"description actual width: {filled}");

            code.Width = new DataGridLength(300);
            grid.RaiseEvent(new DragCompletedEventArgs(0, 0, canceled: false)
            {
                RoutedEvent = Thumb.DragCompletedEvent,
            });
            Settle(host);

            Assert.Equal(300d, fixture.Service.GetWidth(TableColumnIds.Diagnostics, TableColumnKeys.Code));
            Assert.Equal(filled, description.ActualWidth);
        });
    }

    [Fact]
    public void The_horizontal_scroll_bar_starts_at_the_table_edge_with_frozen_columns()
    {
        StaTest.Run(() =>
        {
            using TableColumnsFixture fixture = new();
            (DataGrid grid, _, _, _) = CreateGrid(fixture.ViewModel, frozen: true);

            Layout(grid, width: 400);

            ScrollViewer viewer = FindScrollViewer(grid);
            Assert.True(viewer.ScrollableWidth > 0, $"scrollable width: {viewer.ScrollableWidth}");

            ScrollBar bar = FindHorizontalScrollBar(viewer);
            Point origin = bar.TransformToAncestor(grid).Transform(new Point(0, 0));
            Assert.InRange(origin.X, 0, 1.5);
            Assert.True(
                bar.ActualWidth >= viewer.ActualWidth - 2,
                $"bar width: {bar.ActualWidth}, viewport: {viewer.ActualWidth}");
        });
    }

    private static (DataGrid Grid, DataGridTemplateColumn Code, DataGridTemplateColumn Description, DataGridTemplateColumn Tags)
        CreateGrid(TableColumnsViewModel viewModel, bool frozen = false)
    {
        DataGrid grid = new()
        {
            AutoGenerateColumns = false,
            HeadersVisibility = DataGridHeadersVisibility.Column,
        };
        if (frozen)
        {
            DataGridTemplateColumn frozenColumn = new()
            {
                Width = new DataGridLength(32),
                MinWidth = 32,
                MaxWidth = 32,
            };
            grid.Columns.Add(frozenColumn);
            grid.FrozenColumnCount = 1;
        }

        DataGridTemplateColumn code = new() { Width = DataGridLength.Auto, MinWidth = 76 };
        TableColumns.SetKey(code, TableColumnKeys.Code);
        DataGridTemplateColumn description = new()
        {
            Width = new DataGridLength(1, DataGridLengthUnitType.Star),
            MinWidth = 200,
        };
        TableColumns.SetKey(description, TableColumnKeys.Description);
        DataGridTemplateColumn tags = new() { Width = DataGridLength.Auto, MinWidth = 96 };
        TableColumns.SetKey(tags, TableColumnKeys.Tags);
        grid.Columns.Add(code);
        grid.Columns.Add(description);
        grid.Columns.Add(tags);
        grid.ItemsSource = new object[] { new() };

        TableColumns.SetSource(grid, viewModel);
        return (grid, code, description, tags);
    }

    private static Border Layout(DataGrid grid, double width)
    {
        Border host = new()
        {
            Width = width,
            Height = 320,
            Child = grid,
        };

        Resize(host, width);
        return host;
    }

    private static void Resize(Border host, double width)
    {
        host.Width = width;
        host.Measure(new Size(width, 320));
        host.Arrange(new Rect(0, 0, width, 320));
        Settle(host);
    }

    private static void Settle(Border host)
    {
        host.UpdateLayout();

        // The table computes its column widths after the layout pass at the loaded priority, and the
        // attached behavior fills the stretching column after that.
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        host.UpdateLayout();
    }

    private static ScrollViewer FindScrollViewer(DataGrid grid)
    {
        grid.ApplyTemplate();

        ScrollViewer? viewer = grid.Template?.FindName("DG_ScrollViewer", grid) as ScrollViewer;
        if (viewer is not null) return viewer;

        ScrollViewer? nested = FindChild<ScrollViewer>(grid);
        return nested ?? throw new InvalidOperationException("The table has no scroll viewer.");
    }

    private static ScrollBar FindHorizontalScrollBar(ScrollViewer viewer)
    {
        viewer.ApplyTemplate();
        return viewer.Template?.FindName("PART_HorizontalScrollBar", viewer) as ScrollBar
            ?? throw new InvalidOperationException("The table has no horizontal scroll bar.");
    }

    private static T? FindChild<T>(DependencyObject parent)
        where T : DependencyObject
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match) return match;

            T? nested = FindChild<T>(child);
            if (nested is not null) return nested;
        }

        return null;
    }

    /// <summary>Builds the table state fixture with the saved widths of the tests.</summary>
    private sealed class TableColumnsFixture : IDisposable
    {
        public TableColumnsFixture(params (string Key, double? Pixels)[] widths)
        {
            TestValueStore<TableColumnsSettings> store = new()
            {
                CurrentValue = new TableColumnsSettings
                {
                    Widths = widths
                        .Where(width => width.Pixels.HasValue)
                        .Select(width => new TableColumnWidth
                        {
                            Table = TableColumnIds.Diagnostics,
                            Column = width.Key,
                            Pixels = width.Pixels!.Value,
                        })
                        .ToList(),
                },
            };

            Service = new TableColumnsService(store);
            ViewModel = new TableColumnsViewModel(
                TableColumnIds.Diagnostics,
                Service,
                [
                    new(TableColumnKeys.Code, () => "Code"),
                    new(TableColumnKeys.Description, () => "Description"),
                    new(TableColumnKeys.Tags, () => "Tags"),
                ]);
        }

        public TableColumnsService Service { get; }

        public TableColumnsViewModel ViewModel { get; }

        public void Dispose()
        {
            ViewModel.Dispose();
            Service.Dispose();
        }
    }
}
