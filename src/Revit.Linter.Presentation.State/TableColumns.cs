using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Revit.Linter.Presentation.ViewModels;
using VolocyNazad.Wpf.DependencyProperties;

namespace Revit.Linter.Presentation;

/// <summary>
/// Applies the remembered column visibility and widths to a table.
/// </summary>
/// <remarks>
/// Set <see cref="SourceProperty"/> on the <see cref="DataGrid"/> to its pane view model and
/// <see cref="KeyProperty"/> on each data column. A column without a key, such as an action icon column,
/// is never hidden and keeps its declared width. A column keeps its declared width until the user drags
/// its header; the finished drag is stored, so the next session opens the table with that width. The
/// column declared with a star width takes the room the other columns leave until the user drags it;
/// the width the user dragged it to then stays fixed, and a table whose columns no longer fit scrolls
/// horizontally instead of squeezing a column. When the star column is hidden, the next visible data
/// column takes the leftover space until the star column returns. Hiding a column does not change the
/// current sort.
/// </remarks>
[GenerateAttachedDependencyProperty<TableColumnsViewModel>(
    "Source",
    IsNullable = true,
    OnChanged = nameof(OnSourceChanged),
    XmlDocumentation = "Identifies the column visibility and widths of a table.",
    GetterXmlDocumentation = "<summary>Gets the column visibility and widths applied to a table.</summary>",
    SetterXmlDocumentation = "<summary>Sets the column visibility and widths applied to a table.</summary>")]
[GenerateAttachedDependencyProperty<string>(
    "Key",
    IsNullable = true,
    XmlDocumentation = "Identifies the stored key of a hideable table column.",
    GetterXmlDocumentation = "<summary>Gets the stored key of a table column, or null for a column that is never hidden.</summary>",
    SetterXmlDocumentation = "<summary>Sets the stored key of a table column; a column without a key is never hidden.</summary>")]
public static partial class TableColumns
{
    private const double WidthTolerance = 0.5;

    private static readonly ConditionalWeakTable<DataGrid, TableState> States = new();

    private static void OnSourceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not DataGrid grid) return;

        TableState state = States.GetValue(grid, _ => new TableState());
        state.Detach(grid);

        if (args.NewValue is TableColumnsViewModel source)
        {
            state.Attach(source, grid);
        }

        Apply(grid);
    }

    private static void Grid_Loaded(object sender, RoutedEventArgs args)
    {
        if (sender is DataGrid grid) Apply(grid);
    }

    private static void Grid_SizeChanged(object sender, SizeChangedEventArgs args)
    {
        if (sender is DataGrid grid && States.TryGetValue(grid, out TableState? state))
        {
            state.AllowFill();
            state.ScheduleFillWidth(grid);
        }
    }

    private static void SaveWidths(DataGrid grid, TableState state)
    {
        if (state.Source is null) return;

        foreach (DataGridColumn column in grid.Columns)
        {
            // A header's left grip resizes the previous column, so the event does not name the column
            // that changed. A fill column is a user width only when it no longer matches the width
            // the layout gave it.
            if (ReferenceEquals(column, state.FillColumn) && state.HasLayoutFillWidth(column)) continue;

            string? key = GetKey(column);
            if (key is null || key.Length == 0 || !column.Width.IsAbsolute) continue;
            state.Source.SetWidth(key, column.Width.Value);
        }

        // The fill column keeps the width the user just dragged it to. Other columns already hold
        // theirs, so the table must not re-fill them or move the fill column.
        state.AdoptFilledWidth();
    }

    private static void Apply(DataGrid grid)
    {
        if (!States.TryGetValue(grid, out TableState? state) || state.Source is null) return;

        DataGridColumn[] keyed = grid.Columns
            .Where(column => !string.IsNullOrEmpty(GetKey(column)))
            .ToArray();
        if (keyed.Length == 0) return;

        state.CaptureStretchColumn(grid);
        state.AllowFill();
        state.CaptureDeclaredWidths(keyed);

        foreach (DataGridColumn column in keyed)
        {
            string key = GetKey(column)!;
            if (state.Source.GetWidth(key) is { } pixels)
                column.Width = new DataGridLength(pixels);
            else if (state.DeclaredWidth(column) is { } declared)
                column.Width = declared;
        }

        foreach (DataGridColumn column in keyed)
        {
            column.Visibility = state.Source.IsVisible(GetKey(column)!) ? Visibility.Visible : Visibility.Collapsed;
        }

        state.ChooseFillColumn(keyed);
        state.ScheduleFillWidth(grid);
    }

    private static DataGridColumn? NextVisible(DataGridColumn[] columns, DataGridColumn reference)
    {
        int index = Array.IndexOf(columns, reference);
        for (int next = index + 1; next < columns.Length; next++)
        {
            if (columns[next].Visibility == Visibility.Visible) return columns[next];
        }

        return null;
    }

    private static bool IsHeaderDrag(object? source) => source switch
    {
        Thumb { TemplatedParent: DataGridColumnHeader } => true,
        DataGridColumnHeader => true,
        _ => false,
    };

    private sealed class TableState
    {
        private readonly Dictionary<DataGridColumn, DataGridLength> _declaredWidths = new();
        private EventHandler? _changed;
        private DragStartedEventHandler? _resizeStarted;
        private DragCompletedEventHandler? _resizeCompleted;
        private SizeChangedEventHandler? _sizeChanged;
        private ScrollChangedEventHandler? _scrollChanged;
        private ScrollViewer? _viewer;
        private bool _stretchCaptured;
        private bool _dragging;
        private bool _freezeFill;
        private bool _fillWidthPending;
        private double _layoutFillWidth = double.NaN;

        public TableColumnsViewModel? Source { get; private set; }

        /// <summary>Gets the column the view declares with a star width.</summary>
        public DataGridColumn? StretchColumn { get; private set; }

        public DataGridColumn? FillColumn { get; private set; }

        public DataGridLength FillColumnRestoreWidth { get; private set; }

        public double FillColumnOwnWidth { get; private set; }

        public void Attach(TableColumnsViewModel source, DataGrid grid)
        {
            Source = source;
            _changed = (_, _) => Apply(grid);
            source.VisibilityChanged += _changed;
            grid.Loaded -= Grid_Loaded;
            grid.Loaded += Grid_Loaded;

            _sizeChanged = (_, _) => ScheduleFillWidth(grid);
            grid.SizeChanged += _sizeChanged;

            // A header grip is a Thumb: its completed drag is one finished resize, so the width is
            // written once instead of on every mouse move. A drag of another Thumb changes no width.
            _resizeStarted = (_, args) =>
            {
                if (IsHeaderDrag(args.OriginalSource)) _dragging = true;
            };
            grid.AddHandler(Thumb.DragStartedEvent, _resizeStarted, handledEventsToo: true);

            _resizeCompleted = (_, _) =>
            {
                _dragging = false;
                _freezeFill = true;
                SaveWidths(grid, this);
            };
            grid.AddHandler(Thumb.DragCompletedEvent, _resizeCompleted, handledEventsToo: true);
        }

        public void Detach(DataGrid grid)
        {
            if (Source is not null && _changed is not null)
                Source.VisibilityChanged -= _changed;

            if (_resizeStarted is not null)
                grid.RemoveHandler(Thumb.DragStartedEvent, _resizeStarted);

            if (_resizeCompleted is not null)
                grid.RemoveHandler(Thumb.DragCompletedEvent, _resizeCompleted);

            if (_sizeChanged is not null)
                grid.SizeChanged -= _sizeChanged;

            if (_viewer is not null && _scrollChanged is not null)
                _viewer.ScrollChanged -= _scrollChanged;

            // The fill column belongs to the table, not to the visibility model: give its own width back
            // even when the table is detached from the model mid-session.
            RestoreFillColumn();

            Source = null;
            _viewer = null;
            _changed = null;
            _resizeStarted = null;
            _resizeCompleted = null;
            _sizeChanged = null;
            _scrollChanged = null;
            _dragging = false;
            _freezeFill = false;
        }

        public void AllowFill() => _freezeFill = false;

        /// <summary>Remembers the width each column declares before a saved width replaces it.</summary>
        public void CaptureDeclaredWidths(DataGridColumn[] columns)
        {
            if (_declaredWidths.Count == columns.Length) return;

            for (int index = 0; index < columns.Length; index++)
            {
                DataGridColumn column = columns[index];
                if (_declaredWidths.ContainsKey(column)) continue;
                _declaredWidths[column] = column.Width;
            }
        }

        /// <summary>Gets the width a column declared, or <see langword="null"/> for an unknown column.</summary>
        public DataGridLength? DeclaredWidth(DataGridColumn column) =>
            _declaredWidths.TryGetValue(column, out DataGridLength width) ? width : null;

        public void CaptureStretchColumn(DataGrid grid)
        {
            if (_stretchCaptured || grid.Columns.Count == 0) return;

            _stretchCaptured = true;
            StretchColumn = grid.Columns.FirstOrDefault(column => column.Width.IsStar);
        }

        public void RestoreFillColumn()
        {
            if (FillColumn is null) return;

            string? key = GetKey(FillColumn);
            FillColumn.Width = key is not null && Source?.GetWidth(key) is { } saved
                ? new DataGridLength(saved)
                : FillColumnRestoreWidth;
            FillColumn = null;
        }

        /// <summary>
        /// Chooses the star column, or the next visible data column while it is hidden, to take the
        /// room the other columns leave. The width is set later, once the table has been laid out.
        /// </summary>
        public void ChooseFillColumn(DataGridColumn[] keyed)
        {
            DataGridColumn[] visible = keyed
                .Where(column => column.Visibility == Visibility.Visible)
                .ToArray();
            if (visible.Length == 0) return;

            DataGridColumn? target = null;
            if (StretchColumn is { Visibility: Visibility.Visible } stretch)
                target = stretch;
            else if (StretchColumn is not null)
                target = NextVisible(keyed, StretchColumn);
            target ??= visible[visible.Length - 1];

            if (ReferenceEquals(target, FillColumn)) return;

            RestoreFillColumn();
            FillColumn = target;
            FillColumnRestoreWidth = target.Width;
            FillColumnOwnWidth = GetOwnWidth(target);
            _layoutFillWidth = double.NaN;
        }

        public void ScheduleFillWidth(DataGrid grid)
        {
            if (_fillWidthPending) return;

            _fillWidthPending = true;
            grid.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                _fillWidthPending = false;
                ResizeFillColumn(grid);
            }));
        }

        public bool HasLayoutFillWidth(DataGridColumn column) =>
            !double.IsNaN(_layoutFillWidth) &&
            column.Width.IsAbsolute &&
            Math.Abs(column.Width.Value - _layoutFillWidth) < WidthTolerance;

        public void AdoptFilledWidth()
        {
            if (FillColumn is { } filler && filler.Width.IsAbsolute)
                _layoutFillWidth = filler.Width.Value;
        }

        private double GetOwnWidth(DataGridColumn column)
        {
            // The room a star column takes is not a width the user chose, so the stretch column keeps
            // the width the view declares as its narrowest width.
            double own = column.MinWidth;
            if (ReferenceEquals(column, StretchColumn)) return own;

            if (column.Width.IsAbsolute) return Math.Max(own, column.Width.Value);
            return Math.Max(own, column.ActualWidth);
        }

        private void ResizeFillColumn(DataGrid grid)
        {
            // A header drag sets the width itself; the fill follows the finished width.
            if (Source is null || FillColumn is not { } fillColumn || _dragging || _freezeFill) return;

            EnsureScrollViewer(grid);
            WidenHorizontalScrollBar(grid);
            if (_viewer is null || _viewer.ViewportWidth <= 0) return;

            double occupied = 0;
            foreach (DataGridColumn column in grid.Columns)
            {
                if (ReferenceEquals(column, fillColumn) || column.Visibility != Visibility.Visible) continue;
                occupied += GetOccupiedWidth(column);
            }

            double narrowest = FillColumnOwnWidth;
            string? key = GetKey(fillColumn);
            double? saved = key is null ? null : Source.GetWidth(key);
            if (saved is { } exact)
                narrowest = Math.Max(narrowest, exact);

            // A width the user dragged the fill column to stays exact: it no longer grows into free
            // room or shrinks back. Only an untouched fill column takes the room the others leave.
            double width = saved ?? Math.Max(narrowest, _viewer.ViewportWidth - occupied);
            if (fillColumn.MaxWidth is > 0 and < double.PositiveInfinity)
                width = Math.Min(width, fillColumn.MaxWidth);

            _layoutFillWidth = width;

            // A star column takes its room from the layout, so it has no fixed width to compare with.
            if (fillColumn.Width.IsAbsolute && Math.Abs(fillColumn.Width.Value - width) < WidthTolerance) return;

            // An absolute width keeps the column from being squeezed below the width the user chose,
            // so the table scrolls sideways when the columns no longer fit.
            fillColumn.Width = new DataGridLength(width);
        }

        private void EnsureScrollViewer(DataGrid grid)
        {
            if (_viewer is not null) return;

            grid.ApplyTemplate();
            _viewer = grid.Template?.FindName("DG_ScrollViewer", grid) as ScrollViewer;
            if (_viewer is null) return;

            _scrollChanged = (_, args) =>
            {
                // A wider or narrower viewport means a different vertical bar or pane width, not a
                // column the user just resized.
                if (args.ViewportWidthChange != 0) ScheduleFillWidth(grid);
            };
            _viewer.ScrollChanged += _scrollChanged;
        }

        private void WidenHorizontalScrollBar(DataGrid grid)
        {
            if (_viewer is null) return;

            _viewer.ApplyTemplate();
            if (_viewer.Template?.FindName("PART_HorizontalScrollBar", _viewer) is not ScrollBar bar) return;

            // Frozen columns push the scroll bar to the right, so it looks cut off. The bar row is
            // below the cells, and a negative margin lets it start at the table edge.
            double frozenWidth = 0;
            int frozenCount = Math.Min(grid.FrozenColumnCount, grid.Columns.Count);
            for (int index = 0; index < frozenCount; index++)
                frozenWidth += GetOccupiedWidth(grid.Columns[index]);

            bar.Margin = frozenWidth > 0 ? new Thickness(-frozenWidth, 0, 0, 0) : default;
        }

        private static double GetOccupiedWidth(DataGridColumn column)
        {
            if (column.ActualWidth > 0) return column.ActualWidth;
            if (column.Width.IsAbsolute) return column.Width.Value;
            return column.MinWidth;
        }
    }
}
