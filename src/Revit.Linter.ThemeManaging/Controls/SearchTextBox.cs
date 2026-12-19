using Revit.Linter.Core.Abstractions.Models;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Revit.Linter.ThemeManaging.Controls;

/// <summary>
/// A search text box that offers the recent search texts below it.
/// </summary>
/// <remarks>
/// The shared <c>LinterSearchTextBox</c> template supplies the search field border, the two search
/// switches, the popup and the list through the <c>PART_SearchBox</c>, <c>PART_SearchHistoryPopup</c>
/// and <c>PART_SearchHistoryList</c> parts. While the box has keyboard focus, the list shows the
/// <see cref="History"/> entries that contain the typed text, or the whole history when the box is
/// empty. <see cref="MatchCase"/> and <see cref="MatchWholeWord"/> apply the same comparison as the
/// table search and also drive the two switches of the template. The list does not take keyboard focus;
/// Down and Up move the highlighted entry, Enter applies it, and Escape closes the list. A chosen entry
/// is written to the box and pushed to its binding source at once, so the search and its history update
/// without waiting for the focus to leave.
/// </remarks>
[TemplatePart(Name = "PART_SearchBox", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_SearchHistoryPopup", Type = typeof(Popup))]
[TemplatePart(Name = "PART_SearchHistoryList", Type = typeof(ListBox))]
public sealed class SearchTextBox : TextBox
{
    /// <summary>
    /// Identifies the <see cref="History"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty HistoryProperty = DependencyProperty.Register(
        nameof(History),
        typeof(IEnumerable<string>),
        typeof(SearchTextBox),
        new FrameworkPropertyMetadata(null, OnHistoryChanged));

    /// <summary>
    /// Identifies the <see cref="MatchCase"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty MatchCaseProperty = DependencyProperty.Register(
        nameof(MatchCase),
        typeof(bool),
        typeof(SearchTextBox),
        new FrameworkPropertyMetadata(false, OnMatchOptionsChanged));

    /// <summary>
    /// Identifies the <see cref="MatchWholeWord"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty MatchWholeWordProperty = DependencyProperty.Register(
        nameof(MatchWholeWord),
        typeof(bool),
        typeof(SearchTextBox),
        new FrameworkPropertyMetadata(false, OnMatchOptionsChanged));

    /// <summary>
    /// Identifies the <see cref="MatchCaseText"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty MatchCaseTextProperty = DependencyProperty.Register(
        nameof(MatchCaseText),
        typeof(string),
        typeof(SearchTextBox),
        new FrameworkPropertyMetadata(null));

    /// <summary>
    /// Identifies the <see cref="MatchCaseDescription"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty MatchCaseDescriptionProperty = DependencyProperty.Register(
        nameof(MatchCaseDescription),
        typeof(string),
        typeof(SearchTextBox),
        new FrameworkPropertyMetadata(null));

    /// <summary>
    /// Identifies the <see cref="MatchWholeWordText"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty MatchWholeWordTextProperty = DependencyProperty.Register(
        nameof(MatchWholeWordText),
        typeof(string),
        typeof(SearchTextBox),
        new FrameworkPropertyMetadata(null));

    /// <summary>
    /// Identifies the <see cref="MatchWholeWordDescription"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty MatchWholeWordDescriptionProperty = DependencyProperty.Register(
        nameof(MatchWholeWordDescription),
        typeof(string),
        typeof(SearchTextBox),
        new FrameworkPropertyMetadata(null));

    private readonly List<string> _suggestionBuffer = [];
    private readonly SuggestionCollection _suggestions = [];
    private FrameworkElement? _searchBox;
    private Popup? _popup;
    private ListBox? _listBox;
    private INotifyCollectionChanged? _observedHistory;
    private Window? _observedWindow;
    private bool _isAcceptingSuggestion;

    /// <summary>Initializes the search text box.</summary>
    public SearchTextBox()
    {
        GotKeyboardFocus += OnGotKeyboardFocus;
        LostKeyboardFocus += OnLostKeyboardFocus;
        PreviewMouseLeftButtonDown += OnPreviewMouseLeftButtonDown;
        PreviewKeyDown += OnPreviewKeyDown;
        TextChanged += OnTextChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsVisibleChanged += OnIsVisibleChanged;
    }

    /// <summary>Gets or sets the recent search texts offered below the box.</summary>
    public IEnumerable<string>? History
    {
        get => (IEnumerable<string>?)GetValue(HistoryProperty);
        set => SetValue(HistoryProperty, value);
    }

    /// <summary>Gets or sets whether the history suggestions match the case of the typed text.</summary>
    public bool MatchCase
    {
        get => (bool)GetValue(MatchCaseProperty);
        set => SetValue(MatchCaseProperty, value);
    }

    /// <summary>Gets or sets whether the history suggestions match whole words only.</summary>
    public bool MatchWholeWord
    {
        get => (bool)GetValue(MatchWholeWordProperty);
        set => SetValue(MatchWholeWordProperty, value);
    }

    /// <summary>Gets or sets the tooltip title of the match-case switch.</summary>
    public string? MatchCaseText
    {
        get => (string?)GetValue(MatchCaseTextProperty);
        set => SetValue(MatchCaseTextProperty, value);
    }

    /// <summary>Gets or sets the tooltip description of the match-case switch.</summary>
    public string? MatchCaseDescription
    {
        get => (string?)GetValue(MatchCaseDescriptionProperty);
        set => SetValue(MatchCaseDescriptionProperty, value);
    }

    /// <summary>Gets or sets the tooltip title of the whole-word switch.</summary>
    public string? MatchWholeWordText
    {
        get => (string?)GetValue(MatchWholeWordTextProperty);
        set => SetValue(MatchWholeWordTextProperty, value);
    }

    /// <summary>Gets or sets the tooltip description of the whole-word switch.</summary>
    public string? MatchWholeWordDescription
    {
        get => (string?)GetValue(MatchWholeWordDescriptionProperty);
        set => SetValue(MatchWholeWordDescriptionProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        DetachTemplateParts();
        _searchBox = GetTemplateChild("PART_SearchBox") as FrameworkElement;
        _popup = GetTemplateChild("PART_SearchHistoryPopup") as Popup;
        _listBox = GetTemplateChild("PART_SearchHistoryList") as ListBox;
        if (_popup is not null) _popup.PlacementTarget = _searchBox ?? this;
        if (_listBox is null) return;
        _listBox.ItemsSource = _suggestions;
        _listBox.Focusable = false;
        _listBox.PreviewMouseLeftButtonDown += OnSuggestionMouseDown;
    }

    private static void OnHistoryChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
        if (dependencyObject is not SearchTextBox searchBox) return;
        searchBox.SubscribeHistory();
        searchBox.RefreshSuggestions();
    }

    private static void OnMatchOptionsChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
        if (dependencyObject is not SearchTextBox searchBox) return;
        searchBox.RefreshSuggestions();
    }

    private void OnGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_isAcceptingSuggestion) return;
        RefreshSuggestions();
    }

    private void OnLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => ClosePopup();

    // The box keeps keyboard focus after Enter or a chosen entry closes the list, so a click on the
    // already focused box raises no GotKeyboardFocus and has to reopen the history itself.
    private void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_isAcceptingSuggestion || _popup is { IsOpen: true }) return;
        if (IsInsideButton(e.OriginalSource as DependencyObject)) return;
        if (IsKeyboardFocused) RefreshSuggestions();
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isAcceptingSuggestion || !IsKeyboardFocused) return;
        RefreshSuggestions();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!IsKeyboardFocused) return;
        if (e.Key is Key.Enter)
        {
            if (_popup is { IsOpen: true } && _listBox?.SelectedItem is string suggestion)
                AcceptSuggestion(suggestion);
            else
                ApplyCurrentText();
            e.Handled = true;
            return;
        }

        if (e.Key is Key.Escape)
        {
            if (_popup is not { IsOpen: true }) return;
            ClosePopup();
            e.Handled = true;
            return;
        }

        if (e.Key is not (Key.Down or Key.Up)) return;
        if (_popup is not { IsOpen: true })
        {
            if (e.Key is not Key.Down) return;
            RefreshSuggestions();
            e.Handled = _popup is { IsOpen: true };
            return;
        }

        MoveSelection(e.Key is Key.Down ? 1 : -1);
        e.Handled = true;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        SubscribeHistory();
        ObserveWindow();
        if (IsKeyboardFocused) RefreshSuggestions();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ClosePopup();
        UnsubscribeHistory();
        UnobserveWindow();
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsVisible) ClosePopup();
    }

    private void SubscribeHistory()
    {
        INotifyCollectionChanged? observable = IsLoaded ? History as INotifyCollectionChanged : null;
        if (ReferenceEquals(observable, _observedHistory)) return;
        UnsubscribeHistory();
        _observedHistory = observable;
        if (_observedHistory is not null) _observedHistory.CollectionChanged += OnHistoryCollectionChanged;
    }

    private void UnsubscribeHistory()
    {
        if (_observedHistory is null) return;
        _observedHistory.CollectionChanged -= OnHistoryCollectionChanged;
        _observedHistory = null;
    }

    private void OnHistoryCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => RefreshSuggestions();

    private void DetachTemplateParts()
    {
        if (_listBox is not null)
        {
            _listBox.PreviewMouseLeftButtonDown -= OnSuggestionMouseDown;
            _listBox.ItemsSource = null;
            _listBox = null;
        }
        if (_popup is not null) _popup.IsOpen = false;
        _popup = null;
        _searchBox = null;
    }

    private void RefreshSuggestions()
    {
        if (_isAcceptingSuggestion || !IsKeyboardFocused || !IsVisible)
        {
            ClosePopup();
            return;
        }

        if (_popup is null || _listBox is null) ApplyTemplate();
        Popup? popup = _popup;
        ListBox? listBox = _listBox;
        if (popup is null || listBox is null)
        {
            ClosePopup();
            return;
        }

        FillSuggestions(
            History,
            Text,
            new SearchMatchOptions(MatchCase, MatchWholeWord),
            _suggestionBuffer);
        if (_suggestionBuffer.Count == 0)
        {
            ClosePopup();
            return;
        }

        _suggestions.ReplaceWith(_suggestionBuffer);
        listBox.SelectedIndex = -1;
        popup.PlacementTarget = _searchBox ?? this;
        popup.Placement = PlacementMode.Bottom;
        double width = _searchBox?.ActualWidth ?? ActualWidth;
        if (width > 0) popup.Width = width;
        if (!popup.IsOpen) popup.IsOpen = true;
    }

    internal static void FillSuggestions(
        IEnumerable<string>? history,
        string text,
        SearchMatchOptions options,
        List<string> suggestions)
    {
        suggestions.Clear();
        if (history is null) return;

        string query = text.Trim();
        if (history is IList<string> list)
        {
            for (int index = 0; index < list.Count; index++)
                AddIfMatches(list[index], query, options, suggestions);
            return;
        }

        foreach (string item in history)
            AddIfMatches(item, query, options, suggestions);
    }

    private static void AddIfMatches(
        string? item,
        string query,
        SearchMatchOptions options,
        List<string> suggestions)
    {
        if (item is null || string.IsNullOrWhiteSpace(item)) return;
        if (query.Length > 0 && !SearchTextMatcher.Contains(item, query, options)) return;
        suggestions.Add(item);
    }

    private void MoveSelection(int offset)
    {
        if (_listBox is null || _listBox.Items.Count == 0) return;
        int index = _listBox.SelectedIndex;
        if (index < 0)
            index = offset > 0 ? 0 : _listBox.Items.Count - 1;
        else
            index = Math.Max(0, Math.Min(index + offset, _listBox.Items.Count - 1));
        _listBox.SelectedIndex = index;
        _listBox.ScrollIntoView(_listBox.Items[index]);
    }

    private void OnSuggestionMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_listBox is null || e.OriginalSource is not DependencyObject source) return;
        if (ItemsControl.ContainerFromElement(_listBox, source) is not ListBoxItem item) return;
        if (_listBox.ItemContainerGenerator.ItemFromContainer(item) is not string suggestion) return;
        e.Handled = true;
        AcceptSuggestion(suggestion);
    }

    private void AcceptSuggestion(string suggestion)
    {
        _isAcceptingSuggestion = true;
        try
        {
            Text = suggestion;
            CaretIndex = suggestion.Length;
            GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            ClosePopup();
        }
        finally
        {
            _isAcceptingSuggestion = false;
        }
    }

    private void ApplyCurrentText()
    {
        ClosePopup();
        _isAcceptingSuggestion = true;
        try
        {
            GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }
        finally
        {
            _isAcceptingSuggestion = false;
        }
    }

    private void ClosePopup()
    {
        if (_popup is { IsOpen: true } popup) popup.IsOpen = false;
        if (_listBox is not null) _listBox.SelectedIndex = -1;
    }

    private void ObserveWindow()
    {
        Window? window = Window.GetWindow(this);
        if (ReferenceEquals(window, _observedWindow)) return;
        UnobserveWindow();
        _observedWindow = window;
        if (_observedWindow is not null) _observedWindow.Deactivated += OnWindowDeactivated;
    }

    private void UnobserveWindow()
    {
        if (_observedWindow is null) return;
        _observedWindow.Deactivated -= OnWindowDeactivated;
        _observedWindow = null;
    }

    private void OnWindowDeactivated(object? sender, EventArgs e) => ClosePopup();

    private bool IsInsideButton(DependencyObject? source)
    {
        while (source is not null && !ReferenceEquals(source, this))
        {
            if (source is ButtonBase) return true;
            source = source is Visual ? VisualTreeHelper.GetParent(source) : LogicalTreeHelper.GetParent(source);
        }
        return false;
    }

    private sealed class SuggestionCollection : ObservableCollection<string>
    {
        public void ReplaceWith(IReadOnlyList<string> items)
        {
            if (HasSameItems(items)) return;

            Items.Clear();
            for (int index = 0; index < items.Count; index++) Items.Add(items[index]);
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }

        private bool HasSameItems(IReadOnlyList<string> items)
        {
            if (Count != items.Count) return false;
            for (int index = 0; index < items.Count; index++)
            {
                if (!string.Equals(Items[index], items[index], StringComparison.Ordinal)) return false;
            }
            return true;
        }
    }
}
