using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.DiagnosticTriggersPresenter.ViewModels;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;
using Revit.Linter.Presentation.ViewModels;
using Revit.Linter.Testing;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerListViewModelTests
{
    [Fact]
    public void Search_filters_rows_by_name_condition_checks_and_reports()
    {
        StaTest.Run(() =>
        {
            CultureInfo previousCulture = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            try
            {
                (TriggerListViewModel viewModel, _, _, _, _) = CreateViewModel(
                    CreateTrigger("Sync", isActive: true, sourceType: "documentSynchronized", reportPath: "sync.html", documentFormula: "!property('IsFamilyDocument')"),
                    CreateTrigger("Evening", isActive: true, sourceType: "time", reportPath: "evening.html", timeOfDay: "18:00", checks: ["#Parameters"]),
                    CreateTrigger("Quiet", isActive: false, reportPath: "quiet.html"));
                try
                {
                    Assert.Equal(["Evening", "Quiet", "Sync"], VisibleNames(viewModel));

                    viewModel.SearchField = "parameters";
                    Assert.Equal(["Evening"], VisibleNames(viewModel));

                    viewModel.SearchField = "18:00";
                    Assert.Equal(["Evening"], VisibleNames(viewModel));

                    viewModel.SearchField = "synchronize";
                    Assert.Equal(["Sync"], VisibleNames(viewModel));

                    viewModel.SearchField = "quiet.html";
                    Assert.Equal(["Quiet"], VisibleNames(viewModel));

                    viewModel.SearchField = "families";
                    Assert.Equal(["Sync"], VisibleNames(viewModel));
                }
                finally
                {
                    viewModel.Dispose();
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = previousCulture;
            }
        });
    }

    [Fact]
    public void Active_state_filters_persist_and_respect_the_both_enabled_default()
    {
        StaTest.Run(() =>
        {
            (TriggerListViewModel viewModel, FakeTriggerList triggers, TableStateService state, _, _) = CreateViewModel(
                CreateTrigger("Alpha", isActive: true),
                CreateTrigger("Beta", isActive: false),
                CreateTrigger("Gamma", isActive: true));
            try
            {
                Assert.Equal(["Alpha", "Beta", "Gamma"], VisibleNames(viewModel));
                TriggerStateFilterViewModel activeFilter = viewModel.Filters
                    .OfType<TriggerStateFilterViewModel>()
                    .Single(filter => filter.Key == TriggerStateFilterViewModel.ActiveKey);
                TriggerStateFilterViewModel inactiveFilter = viewModel.Filters
                    .OfType<TriggerStateFilterViewModel>()
                    .Single(filter => filter.Key == TriggerStateFilterViewModel.InactiveKey);
                Assert.Equal(2, activeFilter.Count);
                Assert.Equal(1, inactiveFilter.Count);

                activeFilter.IsActive = false;

                Assert.Equal(["Beta"], VisibleNames(viewModel));
                Assert.False(state.IsFilterActive(
                    TableColumnIds.Triggers, TableFilterGroups.TriggerState, TriggerStateFilterViewModel.ActiveKey));

                using TriggerListViewModel restored = CreateViewModel(
                    triggers,
                    state,
                    new TableColumnsService(new TestValueStore<TableColumnsSettings>())).ViewModel;
                Assert.Equal(["Beta"], VisibleNames(restored));
            }
            finally
            {
                viewModel.Dispose();
            }
        });
    }

    [Fact]
    public void Sort_order_is_saved_and_restored()
    {
        StaTest.Run(() =>
        {
            (TriggerListViewModel viewModel, FakeTriggerList triggers, TableStateService state, _, _) = CreateViewModel(
                CreateTrigger("Beta", isActive: true),
                CreateTrigger("Alpha", isActive: true));
            try
            {
                Assert.Equal(["Alpha", "Beta"], VisibleNames(viewModel));

                SortDescriptionCollection sort = viewModel.CollectionViewSource!.View.SortDescriptions;
                sort.Clear();
                sort.Add(new SortDescription(nameof(TriggerItemViewModel.Name), ListSortDirection.Descending));

                TableSortPreference? saved = state.GetSort(TableColumnIds.Triggers);
                Assert.NotNull(saved);
                Assert.Equal(TableColumnKeys.Name, saved.Column);
                Assert.True(saved.Descending);
                Assert.Equal(["Beta", "Alpha"], VisibleNames(viewModel));

                using TriggerListViewModel restored = CreateViewModel(
                    triggers,
                    state,
                    new TableColumnsService(new TestValueStore<TableColumnsSettings>())).ViewModel;
                Assert.Equal(["Beta", "Alpha"], VisibleNames(restored));
            }
            finally
            {
                viewModel.Dispose();
            }
        });
    }

    [Fact]
    public void Column_visibility_and_reset_view_restore_the_table_defaults()
    {
        StaTest.Run(() =>
        {
            (TriggerListViewModel viewModel, FakeTriggerList triggers, TableStateService state, TableColumnsService columns, _) =
                CreateViewModel(
                    CreateTrigger("Beta", isActive: true),
                    CreateTrigger("Alpha", isActive: false));
            try
            {
                Assert.Equal(6, viewModel.Columns.Columns.Count);
                TableColumnViewModel checksColumn = viewModel.Columns.Columns.Single(
                    column => column.Key == TableColumnKeys.Checks);
                TableColumnViewModel reportColumn = viewModel.Columns.Columns.Single(
                    column => column.Key == TableColumnKeys.Report);

                checksColumn.IsVisible = false;
                reportColumn.IsVisible = false;
                viewModel.Columns.SetWidth(TableColumnKeys.Name, 240);
                viewModel.SearchField = "beta";
                viewModel.Filters.OfType<TriggerStateFilterViewModel>()
                    .Single(filter => filter.Key == TriggerStateFilterViewModel.InactiveKey)
                    .IsActive = false;
                Assert.False(columns.IsVisible(TableColumnIds.Triggers, TableColumnKeys.Checks));
                Assert.Equal(240d, columns.GetWidth(TableColumnIds.Triggers, TableColumnKeys.Name));
                Assert.Equal(["Beta"], VisibleNames(viewModel));

                viewModel.ResetViewCommand.Execute(null);

                Assert.True(columns.IsVisible(TableColumnIds.Triggers, TableColumnKeys.Checks));
                Assert.True(columns.IsVisible(TableColumnIds.Triggers, TableColumnKeys.Report));
                Assert.Null(columns.GetWidth(TableColumnIds.Triggers, TableColumnKeys.Name));
                Assert.Equal(string.Empty, viewModel.SearchField);
                Assert.Null(state.GetSearch(TableColumnIds.Triggers));
                Assert.Null(state.GetSort(TableColumnIds.Triggers));
                Assert.All(viewModel.Filters, filter => Assert.True(filter.IsActive));
                Assert.Equal(["Alpha", "Beta"], VisibleNames(viewModel));
                Assert.Equal(2, triggers.Triggers.Count);
            }
            finally
            {
                viewModel.Dispose();
            }
        });
    }

    [Fact]
    public void Localized_headers_columns_and_filters_follow_the_ui_culture()
    {
        StaTest.Run(() =>
        {
            CultureInfo previousCulture = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
                (TriggerListViewModel english, _, _, _, _) = CreateViewModel(
                    CreateTrigger("Active", isActive: true),
                    CreateTrigger("Inactive", isActive: false));
                try
                {
                    Assert.Equal("Schedule:", english.TriggersLabel);
                    Assert.Equal("Active", english.IsActiveHeader);
                    Assert.Equal("Name", english.NameHeader);
                    Assert.Equal("When", english.WhenHeader);
                    Assert.Equal("Documents", english.DocumentHeader);
                    Assert.Equal("Checks", english.ChecksHeader);
                    Assert.Equal("Reports", english.ReportHeader);
                    Assert.Equal(
                        ["Active", "Name", "When", "Documents", "Checks", "Reports"],
                        english.Columns.Columns.Select(column => column.Title));
                    Assert.Contains(
                        english.Filters.OfType<TriggerStateFilterViewModel>(),
                        filter => filter.ToString() == "1 Active");
                    Assert.Contains(
                        english.Filters.OfType<TriggerStateFilterViewModel>(),
                        filter => filter.ToString() == "1 Inactive");
                }
                finally
                {
                    english.Dispose();
                }

                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru");
                (TriggerListViewModel russian, _, _, _, _) = CreateViewModel(
                    CreateTrigger("Active", isActive: true),
                    CreateTrigger("Inactive", isActive: false));
                try
                {
                    Assert.Equal("Расписание:", russian.TriggersLabel);
                    Assert.Equal("Активен", russian.IsActiveHeader);
                    Assert.Equal("Наименование", russian.NameHeader);
                    Assert.Equal("Когда", russian.WhenHeader);
                    Assert.Equal("Документы", russian.DocumentHeader);
                    Assert.Equal("Проверки", russian.ChecksHeader);
                    Assert.Equal("Отчёты", russian.ReportHeader);
                    Assert.Equal(
                        ["Активен", "Наименование", "Когда", "Документы", "Проверки", "Отчёты"],
                        russian.Columns.Columns.Select(column => column.Title));
                    Assert.Contains(
                        russian.Filters.OfType<TriggerStateFilterViewModel>(),
                        filter => filter.ToString() == "1 Активные");
                    Assert.Contains(
                        russian.Filters.OfType<TriggerStateFilterViewModel>(),
                        filter => filter.ToString() == "1 Неактивные");
                }
                finally
                {
                    russian.Dispose();
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = previousCulture;
            }
        });
    }

    [Fact]
    public void Delete_trigger_asks_for_confirmation_and_removes_the_row()
    {
        StaTest.Run(() =>
        {
            (TriggerListViewModel viewModel, FakeTriggerList triggers, _, _, _) = CreateViewModel(
                CreateTrigger("Remove", isActive: true),
                CreateTrigger("Keep", isActive: true));
            FakeConfirmationDialog confirmation = new() { Result = false };
            try
            {
                viewModel.Dispose();
                viewModel = CreateConfirmationViewModel(triggers, confirmation);
                TriggerItemViewModel row = viewModel.Triggers.Single(item => item.Name == "Remove");

                viewModel.DeleteTriggerCommand.ExecuteAsync(row).GetAwaiter().GetResult();

                Assert.Equal(1, confirmation.Calls);
                Assert.Contains("Remove", confirmation.LastRequest?.Content?.ToString(), StringComparison.Ordinal);
                Assert.Equal(2, triggers.Triggers.Count);

                confirmation.Result = true;
                viewModel.DeleteTriggerCommand.ExecuteAsync(row).GetAwaiter().GetResult();

                Assert.Equal(2, confirmation.Calls);
                Assert.Equal("Keep", Assert.Single(triggers.Triggers).Name);
                Assert.Equal(["Keep"], VisibleNames(viewModel));
            }
            finally
            {
                viewModel.Dispose();
            }
        });
    }

    [Fact]
    public void Alerts_of_the_trigger_pane_are_shown_one_at_a_time_and_switch_with_arrows()
    {
        StaTest.Run(() =>
        {
            FakeAlertService alerts = new();
            alerts.Show(new AlertRequest("other", AlertPlacement.Diagnostics, AlertSeverity.Info, "Other", ""));
            alerts.Show(new AlertRequest("first", AlertPlacement.Triggers, AlertSeverity.Info, "First", "Message"));
            alerts.Show(new AlertRequest("second", AlertPlacement.Triggers, AlertSeverity.Info, "Second", "Message"));
            using TriggerListViewModel viewModel = new(
                new FakeTriggerList(),
                new FakeConfigurationPaths(),
                new FakeShellLauncher(),
                new FakeDocumentationLauncher(),
                new FakeDialog(),
                new FakeConfirmationDialog(),
                new SilentRevitEventSource(),
                new TableColumnsService(new TestValueStore<TableColumnsSettings>()),
                new TableStateService(new TestValueStore<TableStateSettings>()),
                alerts,
                NullLogger<TriggerListViewModel>.Instance);
            try
            {
                Assert.True(viewModel.HasAlerts);
                Assert.Equal("First", viewModel.CurrentAlert!.Title);
                Assert.Equal("1 / 2", viewModel.CurrentAlert.CounterText);

                viewModel.CurrentAlert.NextCommand.Execute(null);
                Assert.Equal("Second", viewModel.CurrentAlert.Title);
                Assert.Equal("2 / 2", viewModel.CurrentAlert.CounterText);

                viewModel.CurrentAlert.PreviousCommand.Execute(null);
                Assert.Equal("First", viewModel.CurrentAlert.Title);

                alerts.Show(new AlertRequest("first", AlertPlacement.Triggers, AlertSeverity.Info, "Latest", "Message"));
                Assert.Equal("Latest", viewModel.CurrentAlert.Title);
                Assert.Equal("1 / 2", viewModel.CurrentAlert.CounterText);

                viewModel.CurrentAlert.DismissCommand.Execute(null);
                Assert.Equal("Second", viewModel.CurrentAlert.Title);
                viewModel.CurrentAlert.DismissCommand.Execute(null);
                Assert.False(viewModel.HasAlerts);
            }
            finally
            {
                viewModel.Dispose();
            }
        });
    }

    [Fact]
    public void An_external_trigger_configuration_change_shows_an_alert_in_the_schedule_pane()
    {
        StaTest.Run(() =>
        {
            CultureInfo previousCulture = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            try
            {
                FakeAlertService alerts = new();
                FakeTriggerList triggers = new(CreateTrigger("Saved", isActive: true));
                using TriggerListViewModel viewModel = new(
                    triggers,
                    new FakeConfigurationPaths(),
                    new FakeShellLauncher(),
                    new FakeDocumentationLauncher(),
                    new FakeDialog(),
                    new FakeConfirmationDialog(),
                    new SilentRevitEventSource(),
                    new TableColumnsService(new TestValueStore<TableColumnsSettings>()),
                    new TableStateService(new TestValueStore<TableStateSettings>()),
                    alerts,
                    NullLogger<TriggerListViewModel>.Instance);
                try
                {
                    Assert.False(viewModel.HasAlerts);

                    triggers.NotifyExternalChange();

                    Alert alert = Assert.Single(alerts.GetAlerts(AlertPlacement.Triggers));
                    Assert.Equal("Trigger configuration updated", alert.Title);
                    Assert.Contains("Changed:", alert.Message, StringComparison.Ordinal);
                    Assert.True(viewModel.HasAlerts);
                    Assert.Equal("Trigger configuration updated", viewModel.CurrentAlert!.Title);
                }
                finally
                {
                    viewModel.Dispose();
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = previousCulture;
            }
        });
    }

    [Fact]
    public void Row_open_configuration_uses_the_file_that_declares_the_trigger()
    {
        StaTest.Run(() =>
        {
            string mainPath = Path.Combine(Path.GetTempPath(), "triggers.config.yaml");
            string examplePath = Path.Combine(Path.GetTempPath(), "examples", "triggers.config.yaml");
            FakeTriggerList triggers = new(
                CreateTrigger("Main", isActive: true, configurationPath: mainPath),
                CreateTrigger("Example", isActive: true, configurationPath: examplePath));
            FakeShellLauncher launcher = new();
            using TriggerListViewModel viewModel = new(
                triggers,
                new FakeConfigurationPaths(),
                launcher,
                new FakeDocumentationLauncher(),
                new FakeDialog(),
                new FakeConfirmationDialog(),
                new SilentRevitEventSource(),
                new TableColumnsService(new TestValueStore<TableColumnsSettings>()),
                new TableStateService(new TestValueStore<TableStateSettings>()),
                new FakeAlertService(),
                NullLogger<TriggerListViewModel>.Instance);
            try
            {
                TriggerItemViewModel mainRow = viewModel.Triggers.Single(item => item.Name == "Main");
                TriggerItemViewModel exampleRow = viewModel.Triggers.Single(item => item.Name == "Example");

                mainRow.OpenConfigurationCommand.ExecuteAsync(null).GetAwaiter().GetResult();
                Assert.Equal(mainPath, launcher.LastOpenedPath);
                Assert.Equal("open", launcher.LastOperation);
                Assert.True(mainRow.HasConfiguration);

                exampleRow.OpenConfigurationWithCommand.ExecuteAsync(null).GetAwaiter().GetResult();
                Assert.Equal(examplePath, launcher.LastOpenedPath);
                Assert.Equal("openWith", launcher.LastOperation);
                Assert.True(exampleRow.HasConfiguration);
            }
            finally
            {
                viewModel.Dispose();
            }
        });
    }

    private static (TriggerListViewModel ViewModel, FakeTriggerList Triggers, TableStateService State, TableColumnsService Columns, FakeConfigurationPaths Paths)
        CreateViewModel(params ResolvedTrigger[] triggers) =>
        CreateViewModel(
            new FakeTriggerList(triggers),
            new TableStateService(new TestValueStore<TableStateSettings>()),
            new TableColumnsService(new TestValueStore<TableColumnsSettings>()));

    private static (TriggerListViewModel ViewModel, FakeTriggerList Triggers, TableStateService State, TableColumnsService Columns, FakeConfigurationPaths Paths)
        CreateViewModel(
            FakeTriggerList triggers,
            TableStateService state,
            TableColumnsService columnsService)
    {
        FakeConfigurationPaths paths = new();
        TriggerListViewModel viewModel = new(
            triggers,
            paths,
            new FakeShellLauncher(),
            new FakeDocumentationLauncher(),
            new FakeDialog(),
            new FakeConfirmationDialog(),
            new SilentRevitEventSource(),
            columnsService,
            state,
            new FakeAlertService(),
            NullLogger<TriggerListViewModel>.Instance);
        return (viewModel, triggers, state, columnsService, paths);
    }

    private static TriggerListViewModel CreateConfirmationViewModel(
        FakeTriggerList triggers, IConfirmationDialog confirmation) =>
        new(
            triggers,
            new FakeConfigurationPaths(),
            new FakeShellLauncher(),
            new FakeDocumentationLauncher(),
            new FakeDialog(),
            confirmation,
            new SilentRevitEventSource(),
            new TableColumnsService(new TestValueStore<TableColumnsSettings>()),
            new TableStateService(new TestValueStore<TableStateSettings>()),
            new FakeAlertService(),
            NullLogger<TriggerListViewModel>.Instance);

    private static string[] VisibleNames(TriggerListViewModel viewModel) =>
        [.. viewModel.CollectionViewSource!.View.Cast<TriggerItemViewModel>().Select(item => item.Name)];

    private static ResolvedTrigger CreateTrigger(
        string name,
        bool isActive,
        string sourceType = "documentSaved",
        string reportPath = "report.html",
        string? timeOfDay = null,
        IReadOnlyList<string>? checks = null,
        string? documentFormula = null,
        string? configurationPath = null) =>
        new(
            name,
            new TriggerCondition
            {
                Any =
                [
                    new TriggerCondition
                    {
                        Type = sourceType,
                        TimeOfDay = timeOfDay,
                    },
                ],
            },
            checks ?? ["all"],
            documentFormula,
            false,
            TimeSpan.FromMinutes(15),
            [new TriggerReportDestination { Type = "local", Path = reportPath }],
            IsActive: isActive,
            ConfigurationPath: configurationPath);

    private sealed class TestValueStore<TSettings> : IValueStore<TSettings>
        where TSettings : class, new()
    {
        private readonly List<Action<TSettings>> _listeners = [];

        public TSettings CurrentValue { get; set; } = new();

        public IDisposable OnChange(Action<TSettings> listener)
        {
            _listeners.Add(listener);
            return new Subscription(_listeners, listener);
        }

        public void Update(Action<TSettings> change)
        {
            change(CurrentValue);
            foreach (Action<TSettings> listener in _listeners) listener(CurrentValue);
        }

        private sealed class Subscription(
            List<Action<TSettings>> listeners,
            Action<TSettings> listener) : IDisposable
        {
            public void Dispose() => listeners.Remove(listener);
        }
    }

    private sealed class FakeAlertService : IAlertService
    {
        private readonly List<(AlertRequest Request, int Actions)> _entries = [];

        public event EventHandler? Changed;

        public IReadOnlyList<Alert> GetAlerts(AlertPlacement placement) =>
            [.. _entries
                .Where(entry => entry.Request.Placement == placement)
                .Select(entry => new Alert(
                    entry.Request.Id,
                    entry.Request.Severity,
                    entry.Request.Title,
                    entry.Request.Message,
                    [.. (entry.Request.Actions ?? []).Select(action => action.Text)],
                    entry.Request.IsDismissible))];

        public void Show(AlertRequest request)
        {
            int index = _entries.FindIndex(entry => string.Equals(entry.Request.Id, request.Id, StringComparison.Ordinal));
            if (index >= 0) _entries[index] = (request, 0);
            else _entries.Add((request, 0));
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void Dismiss(string id)
        {
            _entries.RemoveAll(entry => string.Equals(entry.Request.Id, id, StringComparison.Ordinal));
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void InvokeAction(string id, int actionIndex)
        {
            _entries.RemoveAll(entry => string.Equals(entry.Request.Id, id, StringComparison.Ordinal));
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class FakeTriggerList(params ResolvedTrigger[] triggers) : ITriggerList
    {
        public List<ResolvedTrigger> Triggers { get; } = [.. triggers];

        public event EventHandler? Changed;

        private EventHandler? _externallyChanged;

        public event EventHandler? ExternallyChanged
        {
            add => _externallyChanged += value;
            remove => _externallyChanged -= value;
        }

        public IReadOnlyList<ResolvedTrigger> GetConfiguredTriggers() => Triggers;

        public void NotifyExternalChange() => Changed?.Invoke(this, EventArgs.Empty);

        public void EnsureConfigurationFile() => _ = Triggers.Count;

        public void SetTriggerActive(string triggerName, bool isActive)
        {
            int index = Triggers.FindIndex(trigger => string.Equals(trigger.Name, triggerName, StringComparison.Ordinal));
            if (index < 0) return;
            Triggers[index] = Triggers[index] with { IsActive = isActive };
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void DeleteTrigger(string triggerName)
        {
            Triggers.RemoveAll(trigger => string.Equals(trigger.Name, triggerName, StringComparison.Ordinal));
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class SilentRevitEventSource : IRevitEventSource
    {
        private Action<RevitEventType>? _changed;
        private Action<string>? _saving;

        public event Action<RevitEventType>? Changed
        {
            add => _changed += value;
            remove => _changed -= value;
        }

        public event Action<string>? Saving
        {
            add => _saving += value;
            remove => _saving -= value;
        }
    }

    private sealed class FakeConfigurationPaths : IConfigurationPaths
    {
        public int RevitVersion => 2025;
        public string Directory => Path.GetTempPath();
        public string ConfigPath => Path.Combine(Directory, "diagnostics.config.yaml");
        public string ExampleConfigPath => Path.Combine(Directory, "examples", "diagnostics.config.yaml");
        public string DebugConfigPath => Path.Combine(Directory, "diagnostics.debug.config.yaml");
        public string PracticalTourConfigPath => Path.Combine(Directory, "tour", "diagnostics.config.yaml");
        public string TriggersConfigPath => Path.Combine(Directory, "triggers.config.yaml");
        public string ExampleTriggersConfigPath => Path.Combine(Directory, "examples", "triggers.config.yaml");
    }

    private sealed class FakeShellLauncher : IShellLauncher
    {
        public string? LastOpenedPath { get; private set; }
        public string? LastOperation { get; private set; }

        public bool Open(string path)
        {
            LastOperation = "open";
            LastOpenedPath = path;
            return true;
        }

        public bool OpenReport(string path) => true;
        public bool OpenFolder(string path) => true;

        public bool OpenWith(string path)
        {
            LastOperation = "openWith";
            LastOpenedPath = path;
            return true;
        }

        public bool OpenInNotepad(string path)
        {
            LastOperation = "openInNotepad";
            LastOpenedPath = path;
            return true;
        }

        public bool RevealInExplorer(string path)
        {
            LastOperation = "reveal";
            LastOpenedPath = path;
            return true;
        }

        public bool OpenUrl(string url) => true;
    }

    private sealed class FakeDocumentationLauncher : IDocumentationLauncher
    {
        public void Open(DocumentationPage page) => _ = page;
    }

    private sealed class FakeDialog : IDialog
    {
        public Task Show(DialogRequest request, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task Show(object content, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeConfirmationDialog : IConfirmationDialog
    {
        public bool Result { get; set; } = true;
        public int Calls { get; private set; }
        public ConfirmationDialogRequest? LastRequest { get; private set; }

        public Task<bool> Show(
            ConfirmationDialogRequest request, CancellationToken cancellationToken = default)
        {
            Calls++;
            LastRequest = request;
            return Task.FromResult(Result);
        }
    }
}
