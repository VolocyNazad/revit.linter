using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Presentation.DesignData;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.ViewModels;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;
using Revit.Linter.DiagnosticTriggersPresenter.ViewModels;

namespace Revit.Linter.DiagnosticTriggersPresenter.DesignData;

/// <summary>Provides representative sample values for the trigger-list view in the XAML designer.</summary>
#pragma warning disable S2325 // The XAML designer binds to instance members only.
internal sealed class TriggerListDesignData : PaneDesignDataBase
{
    private static readonly IReadOnlyList<TriggerRowDesignData> Rows =
    [
        new("After synchronize", true, "after synchronize", "all documents", "all checks", "file HTML: %DOCUMENTS%/reports/Project.html"),
        new("Daily check", false, "at 18:00 on weekdays", "all documents except families", "tag #Parameters", "file JSON: %DOCUMENTS%/reports/Project.json"),
    ];

    /// <summary>Initializes the sample rows, filters and column visibility popup.</summary>
    public TriggerListDesignData()
    {
        SearchField = "sync";
        CollectionViewSource = new() { Source = Rows };
        Columns = new(
        [
            new(IsActiveHeader),
            new(NameHeader),
            new(WhenHeader),
            new(DocumentHeader),
            new(ChecksHeader),
            new(ReportHeader),
        ]);
        Filters =
        [
            new FilterViewModel<TriggerRowDesignData, bool>(
                isActive: true,
                value: true,
                count: 1,
                row => row.IsActive,
                () => TriggerListViewModel.Strings.FilterActiveText,
                key: "active"),
            new FilterViewModel<TriggerRowDesignData, bool>(
                isActive: true,
                value: false,
                count: 1,
                row => !row.IsActive,
                () => TriggerListViewModel.Strings.FilterInactiveText,
                key: "inactive"),
        ];
    }

    /// <summary>Gets the inline alert shown above the table.</summary>
    public AlertViewModel? CurrentAlert { get; } = new(
        new(
            "trigger-configuration-changed",
            AlertSeverity.Info,
            TriggerListViewModel.Strings.ConfigurationChangedTitle,
            TriggerListViewModel.Strings.FormatConfigurationChangedMessage(DateTimeOffset.Now.ToString("g", CultureInfo.CurrentCulture)),
            [],
            IsDismissible: true),
        () => { },
        counterText: "1 / 2",
        previous: () => { },
        next: () => { });

    /// <summary>Gets whether the pane has an inline alert to show.</summary>
    public bool HasAlerts => CurrentAlert is not null;

    /// <summary>Gets the collection view the grid reads its rows from.</summary>
    public CollectionViewSource CollectionViewSource { get; }

    /// <summary>Gets the filters shown in the filter popup.</summary>
    public IEnumerable<FilterViewModel<TriggerRowDesignData, bool>> Filters { get; }

    /// <summary>Gets whether the empty-state message is shown.</summary>
    public bool IsEmpty => false;

    /// <summary>Gets the localized entry-count label of the toolbar.</summary>
    public string TriggersLabel => TriggerListViewModel.Strings.TriggersLabel;

    /// <summary>Gets the localized active column header.</summary>
    public string IsActiveHeader => TriggerListViewModel.Strings.IsActiveHeader;

    /// <summary>Gets the localized name column header.</summary>
    public string NameHeader => TriggerListViewModel.Strings.NameHeader;

    /// <summary>Gets the localized condition column header.</summary>
    public string WhenHeader => TriggerListViewModel.Strings.WhenHeader;

    /// <summary>Gets the localized document column header.</summary>
    public string DocumentHeader => TriggerListViewModel.Strings.DocumentHeader;

    /// <summary>Gets the localized checks column header.</summary>
    public string ChecksHeader => TriggerListViewModel.Strings.ChecksHeader;

    /// <summary>Gets the localized reports column header.</summary>
    public string ReportHeader => TriggerListViewModel.Strings.ReportHeader;

    /// <summary>Gets the localized empty-state text.</summary>
    public string EmptyText => TriggerListViewModel.Strings.EmptyText;

    /// <summary>Gets the localized delete-trigger tooltip.</summary>
    public string DeleteTriggerText => TriggerListViewModel.Strings.DeleteTriggerText;

    /// <summary>Gets the localized filter popup tooltip title.</summary>
    public string MoreFiltersTitle => TriggerListViewModel.Strings.MoreFiltersTitle;

    /// <summary>Gets the localized filter popup tooltip description.</summary>
    public string MoreFiltersDescription => TriggerListViewModel.Strings.MoreFiltersDescription;

    /// <summary>Gets the localized configuration-file menu title.</summary>
    public string OpenConfigurationTitle => TriggerListViewModel.Strings.OpenConfigurationTitle;

    /// <summary>Gets the localized configuration-file menu description.</summary>
    public string OpenConfigurationDescription => TriggerListViewModel.Strings.OpenConfigurationDescription;

    /// <summary>Gets the localized row configuration-file button title.</summary>
    public string OpenRowConfigurationTitle => TriggerListViewModel.Strings.OpenRowConfigurationTitleText;

    /// <summary>Gets the localized row configuration-file button description.</summary>
    public string OpenRowConfigurationDescription => TriggerListViewModel.Strings.OpenRowConfigurationDescriptionText;

    /// <summary>Gets the localized configuration-folder menu title.</summary>
    public string OpenConfigurationFolderTitle => TriggerListViewModel.Strings.OpenConfigurationFolderTitle;

    /// <summary>Gets the localized configuration-folder menu description.</summary>
    public string OpenConfigurationFolderDescription => TriggerListViewModel.Strings.OpenConfigurationFolderDescription;

    /// <summary>Gets the localized documentation button text.</summary>
    public string OpenHelpText => TriggerListViewModel.Strings.OpenHelpText;

    /// <summary>Gets the localized documentation button description.</summary>
    public string OpenHelpDescription => TriggerListViewModel.Strings.OpenHelpDescription;

    /// <summary>Gets the localized menu label that opens the configuration.</summary>
    public string OpenConfigurationText => TriggerListViewModel.Strings.OpenConfigurationText;

    /// <summary>Gets the localized menu label that opens the configuration with another application.</summary>
    public string OpenConfigurationWithText => TriggerListViewModel.Strings.OpenConfigurationWithText;

    /// <summary>Gets the localized menu label that opens the configuration in Notepad.</summary>
    public string OpenConfigurationInNotepadText => TriggerListViewModel.Strings.OpenConfigurationInNotepadText;

    /// <summary>Gets the localized menu label that shows the configuration in File Explorer.</summary>
    public string RevealConfigurationInExplorerText => TriggerListViewModel.Strings.RevealConfigurationInExplorerText;

    /// <summary>Gets the command that initializes the pane when the view is loaded.</summary>
    public ICommand InitializeCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the configuration with its associated application.</summary>
    public ICommand OpenConfigurationCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the configuration through the Windows "Open with" dialog.</summary>
    public ICommand OpenConfigurationWithCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the configuration in Notepad.</summary>
    public ICommand OpenConfigurationInNotepadCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that shows the configuration in File Explorer.</summary>
    public ICommand RevealConfigurationInExplorerCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the configuration folder.</summary>
    public ICommand OpenConfigurationFolderCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the pane documentation.</summary>
    public ICommand OpenHelpCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that deletes a trigger row.</summary>
    public ICommand DeleteTriggerCommand { get; } = new RelayCommand<object?>(_ => { });

    /// <summary>Gets one sample trigger row.</summary>
    /// <param name="Name">The trigger name.</param>
    /// <param name="IsActive">Whether the trigger is active.</param>
    /// <param name="WhenText">The human-readable condition.</param>
    /// <param name="DocumentText">The human-readable document filter.</param>
    /// <param name="ChecksText">The checks the trigger runs.</param>
    /// <param name="ReportText">The report destinations.</param>
    public sealed record TriggerRowDesignData(
        string Name,
        bool IsActive,
        string WhenText,
        string DocumentText,
        string ChecksText,
        string ReportText)
    {
        /// <summary>Gets whether the row has a configuration file to open.</summary>
        public bool HasConfiguration => true;

        /// <summary>Gets the command that opens the trigger configuration.</summary>
        public ICommand OpenConfigurationCommand { get; } = new RelayCommand(() => { });

        /// <summary>Gets the command that opens the trigger configuration with another application.</summary>
        public ICommand OpenConfigurationWithCommand { get; } = new RelayCommand(() => { });

        /// <summary>Gets the command that opens the trigger configuration in Notepad.</summary>
        public ICommand OpenConfigurationInNotepadCommand { get; } = new RelayCommand(() => { });

        /// <summary>Gets the command that reveals the trigger configuration in File Explorer.</summary>
        public ICommand RevealConfigurationInExplorerCommand { get; } = new RelayCommand(() => { });

        /// <summary>Gets the localized menu label that opens the configuration.</summary>
        public string OpenConfigurationText =>
            TriggerListViewModel.Strings.OpenConfigurationText;

        /// <summary>Gets the localized menu label that opens the configuration with another application.</summary>
        public string OpenConfigurationWithText =>
            TriggerListViewModel.Strings.OpenConfigurationWithText;

        /// <summary>Gets the localized menu label that opens the configuration in Notepad.</summary>
        public string OpenConfigurationInNotepadText =>
            TriggerListViewModel.Strings.OpenConfigurationInNotepadText;

        /// <summary>Gets the localized menu label that reveals the configuration in File Explorer.</summary>
        public string RevealConfigurationInExplorerText =>
            TriggerListViewModel.Strings.RevealConfigurationInExplorerText;
    }

    protected override string Localized(string key) =>
        TriggerListViewModel.Strings.GetString(key);
}
#pragma warning restore S2325
