using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Microsoft.Xaml.Behaviors;
using Revit.Linter.Behaviors;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Testing;
using Revit.Linter.ThemeManaging.Controls;
using Revit.Linter.ThemeManaging.Resources;

namespace Revit.Linter.Presentation.Tests;

/// <summary>
/// Covers the shared search controls: the history suggestion filter, the finding-code tooltip,
/// the columns menu properties, the document selector style and the popup toggle behavior.
/// </summary>
public sealed class SearchControlsTests
{
    [Fact]
    public void Empty_history_suggests_nothing()
    {
        List<string> suggestions = ["stale"];

        SearchTextBox.FillSuggestions(null, "wall", new SearchMatchOptions(false, false), suggestions);

        Assert.Empty(suggestions);
    }

    [Fact]
    public void Empty_text_suggests_every_non_blank_history_entry_in_order()
    {
        List<string> suggestions = [];

        SearchTextBox.FillSuggestions(
            ["wall", "  ", "door", "", "fire"],
            "   ",
            new SearchMatchOptions(false, false),
            suggestions);

        Assert.Equal(["wall", "door", "fire"], suggestions);
    }

    [Fact]
    public void Suggestions_follow_the_case_and_whole_word_switches()
    {
        List<string> suggestions = [];
        string[] history = ["Wall top", "wall top", "firewall", "wall"];

        SearchTextBox.FillSuggestions(history, "wall", new SearchMatchOptions(false, false), suggestions);
        Assert.Equal(["Wall top", "wall top", "firewall", "wall"], suggestions);

        SearchTextBox.FillSuggestions(history, "wall", new SearchMatchOptions(true, false), suggestions);
        Assert.Equal(["wall top", "firewall", "wall"], suggestions);

        SearchTextBox.FillSuggestions(history, "wall", new SearchMatchOptions(false, true), suggestions);
        Assert.Equal(["Wall top", "wall top", "wall"], suggestions);
    }

    [Fact]
    public void A_query_without_matches_suggests_nothing()
    {
        List<string> suggestions = ["stale"];

        SearchTextBox.FillSuggestions(
            ["wall", "door"],
            "window",
            new SearchMatchOptions(false, false),
            suggestions);

        Assert.Empty(suggestions);
    }

    [Fact]
    public void Finding_code_tooltip_prefers_the_obsolete_reason_otherwise_the_severity_text()
    {
        StaTest.Run(() =>
        {
            FindingCodeText text = new()
            {
                ObsoleteDescription = "Obsolete reason",
                SeverityText = "Warning",
                IsObsolete = true,
            };

            Assert.Equal("Obsolete reason", text.ToolTip);

            text.ObsoleteDescription = "Updated reason";
            Assert.Equal("Updated reason", text.ToolTip);

            text.IsObsolete = false;
            Assert.Equal("Warning", text.ToolTip);

            text.SeverityText = null;
            Assert.Null(text.ToolTip);
        });
    }

    [Fact]
    public void Columns_menu_exposes_its_inputs_as_dependency_properties()
    {
        StaTest.Run(() =>
        {
            string[] items = ["Code", "Message"];
            ICommand command = new NoOpCommand();
            ColumnsMenu menu = new()
            {
                ItemsSource = items,
                ResetCommand = command,
                ResetText = "Show all",
                Title = "Columns",
                Description = "Choose columns",
            };

            Assert.Same(items, menu.ItemsSource);
            Assert.Same(command, menu.ResetCommand);
            Assert.Equal("Show all", menu.ResetText);
            Assert.Equal("Columns", menu.Title);
            Assert.Equal("Choose columns", menu.Description);
        });
    }

    [Fact]
    public void Columns_menu_template_loads_with_the_shared_resource_dictionary()
    {
        StaTest.Run(() =>
        {
            SharedThemeResources resources = new();
            Style style = Assert.IsType<Style>(resources[typeof(ColumnsMenu)]);
            ColumnsMenu menu = new() { Style = style };

            Assert.True(menu.ApplyTemplate());
            Assert.NotNull(menu.Template);
        });
    }

    [Fact]
    public void Document_selector_style_supplies_the_display_member_and_selected_value_path()
    {
        StaTest.Run(() =>
        {
            SharedThemeResources resources = new();
            Style style = Assert.IsType<Style>(resources[typeof(DocumentSelector)]);
            DocumentSelector selector = new() { Style = style };

            selector.ApplyTemplate();

            Assert.Equal("DisplayName", selector.DisplayMemberPath);
            Assert.Equal("Title", selector.SelectedValuePath);
        });
    }

    [Fact]
    public void Popup_toggle_behavior_keeps_the_button_checked_state_and_popup_in_step()
    {
        StaTest.Run(() =>
        {
            ToggleButton toggle = new();
            TestPopup popup = new();
            PopupToggleBehavior behavior = new() { Popup = popup };
            Interaction.GetBehaviors(toggle).Add(behavior);

            toggle.IsChecked = true;
            Assert.True(popup.IsOpen);
            Assert.Same(toggle, popup.PlacementTarget);

            popup.RaiseClosed();
            Assert.False(toggle.IsChecked);
            Assert.False(popup.IsOpen);

            popup.RaiseOpened();
            Assert.True(toggle.IsChecked);

            toggle.IsChecked = false;
            Assert.False(popup.IsOpen);

            Interaction.GetBehaviors(toggle).Remove(behavior);
            toggle.IsChecked = true;
            Assert.False(popup.IsOpen);
        });
    }

    private sealed class TestPopup : Popup
    {
        public void RaiseOpened() => OnOpened(EventArgs.Empty);

        public void RaiseClosed() => OnClosed(EventArgs.Empty);
    }

    private sealed class NoOpCommand : ICommand
    {
        private EventHandler? _canExecuteChanged;

        public event EventHandler? CanExecuteChanged
        {
            add => _canExecuteChanged += value;
            remove => _canExecuteChanged -= value;
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            _canExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
