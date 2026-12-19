using Revit.Linter.Core.Abstractions.Models;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Revit.Linter.ThemeManaging.Controls;

/// <summary>
/// A search text box that offers the recent search texts below it.
/// </summary>
/// <remarks>
/// The shared <c>LinterSearchTextBox</c> template supplies the popup and the list through the
/// <c>PART_SearchHistoryPopup</c> and <c>PART_SearchHistoryList</c> parts. While the box has keyboard
/// focus, the list shows the <see cref="History"/> entries that contain the typed text, or the whole
/// history when the box is empty. <see cref="MatchCase"/> and <see cref="MatchWholeWord"/> apply the
/// same comparison as the table search. The list does not take keyboard focus; Down and Up move the
/// highlighted entry, Enter applies it, and Escape closes the list. A chosen entry is written to the box
/// and pushed to its binding source at once, so the search and its history update without waiting for the
/// focus to leave.
/// </remarks>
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

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        DetachTemplateParts();
        _popup = GetTemplateChild("PART_SearchHistoryPopup") as Popup;
        _listBox = GetTemplateChild("PART_SearchHistoryList") as ListBox;
        if (_popup is not null) _popup.PlacementTarget = this;
        if (_listBox is null) return;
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
        if (IsKeyboardFocused) RefreshSuggestions();
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isAcceptingSuggestion || !IsKeyboardFocused) return;
        RefreshSuggestions();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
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
            _listBox = null;
        }
        if (_popup is not null) _popup.IsOpen = false;
        _popup = null;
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

        List<string>? suggestions = GetSuggestions(Text);
        if (suggestions is null)
        {
            ClosePopup();
            return;
        }

        listBox.ItemsSource = suggestions;
        listBox.SelectedIndex = -1;
        popup.PlacementTarget = this;
        popup.Placement = PlacementMode.Bottom;
        if (ActualWidth > 0) popup.Width = ActualWidth;
        if (!popup.IsOpen) popup.IsOpen = true;
    }

    private List<string>? GetSuggestions(string text)
    {
        IEnumerable<string>? history = History;
        if (history is null || history is ICollection<string> { Count: 0 }) return null;

        string query = text.Trim();
        SearchMatchOptions options = new(MatchCase, MatchWholeWord);
        List<string>? suggestions = null;
        foreach (string item in history)
        {
            if (string.IsNullOrWhiteSpace(item)) continue;
            if (query.Length > 0 && !SearchTextMatcher.Contains(item, query, options)) continue;
            suggestions ??= new List<string>();
            suggestions.Add(item);
        }
        return suggestions;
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
}
