#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Localization;
using Revit.Linter.Presentation.DesignData;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;
using Revit.Linter.Presentation.ViewModels;
using Revit.Linter.ReportMessaging;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;

namespace Revit.Linter.DiagnosticListPresenter.DesignData;

/// <summary>Provides representative sample values for <see cref="Views.DiagnosticListView"/> in the XAML designer.</summary>
internal sealed class DiagnosticListDesignData
{
    private const string ResourceBaseName = "Revit.Linter.Localization.DiagnosticListPresenter.ViewModels.DiagnosticListViewModel";

    /// <summary>Initializes the column visibility popup with the localized headers of the table.</summary>
    public DiagnosticListDesignData()
    {
        Columns = new(
        [
            new(IsActiveHeader),
            new(CodeHeader),
            new(SeverityHeader),
            new(DescriptionHeader),
            new(TagsHeader),
            new(LastRunHeader),
        ]);
    }

    private static readonly IReadOnlyList<DiagnosticRowDesignData> Rows =
    [
        new DiagnosticRowDesignData
        {
            Code = "TOUR001",
            Description = "Wall has no fire rating assigned. Autodesk Help: Create a Type Catalog",
            DescriptionParts = DiagnosticDescriptionParser.Parse(
                "Wall has no fire rating assigned. [Autodesk Help: Create a Type Catalog](https://help.autodesk.com/view/RVT/2025/ENU/?guid=GUID-FFA71D72-D4C5-416D-BF65-1757657C3CE9)"),
            Severity = DiagnosticSeverity.Warning,
            IsActive = true,
            HasConfiguration = true,
            Tags = ["Tour", "Architecture"],
            ObsoleteDescription = string.Empty,
            LastRunDurationText = "24 ms",
            LastRunDurationSortKey = 24,
        },
        new DiagnosticRowDesignData
        {
            Code = "STDR201",
            Description = "Door has no mark parameter",
            Severity = DiagnosticSeverity.Error,
            IsActive = true,
            HasConfiguration = true,
            CanResetToDefaults = true,
            Tags = ["Doors", "Project"],
            IsNew = true,
            IsPreview = true,
            ObsoleteDescription = string.Empty,
            LastRunDurationText = "1.4 s",
            LastRunDurationSortKey = 1400,
        },
        new DiagnosticRowDesignData
        {
            Code = "CLN101",
            Description = "Duplicate sheets in the project",
            Severity = DiagnosticSeverity.Message,
            IsActive = false,
            HasConfiguration = true,
            CanDelete = true,
            Tags = ["Sheets"],
            IsObsolete = true,
            ObsoleteDescription = "This diagnostic was replaced by STDR201.",
            LastRunDurationText = "—",
            LastRunDurationSortKey = -1,
        },
    ];

    /// <summary>Gets the command that loads the catalog when the pane is shown.</summary>
    public ICommand InitializeCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the documentation of the pane.</summary>
    public ICommand OpenHelpCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the configuration folder.</summary>
    public ICommand OpenConfigurationFolderCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that restores the saved check settings.</summary>
    public ICommand ResetSettingsCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that turns on every diagnostic.</summary>
    public ICommand CheckAllCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that turns off every diagnostic.</summary>
    public ICommand UncheckAllCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that turns on the visible diagnostics.</summary>
    public ICommand CheckVisibleCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that turns off the visible diagnostics.</summary>
    public ICommand UncheckVisibleCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that inverts every diagnostic.</summary>
    public ICommand InvertAllCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that inverts the visible diagnostics.</summary>
    public ICommand InvertVisibleCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that searches for a tag clicked in a row.</summary>
    public ICommand FilterByTagCommand { get; } = new RelayCommand<string?>(_ => { });

    /// <summary>Gets or sets the text of the search box.</summary>
    public string SearchField { get; set; } = "fire";

    /// <summary>Gets the search switches shown next to the search box.</summary>
    public SearchOptionsViewModel SearchOptions { get; } = new();

    /// <summary>Gets the target-type filters shown in the filter popup.</summary>
    public IEnumerable<DiagnosticFilterDesignData> Filters { get; } =
    [
        new DiagnosticFilterDesignData(true, 2, DiagnosticTargetTypeLocalizations.GetString("Element")),
        new DiagnosticFilterDesignData(true, 1, DiagnosticTargetTypeLocalizations.GetString("Document")),
    ];

    /// <summary>Gets the collection view the table binds to, filled with representative rows.</summary>
    public CollectionViewSource CollectionViewSource { get; } = new() { Source = Rows };

    /// <summary>Gets the inline alert shown above the table.</summary>
    public DiagnosticAlertDesignData? CurrentAlert { get; } =
        new DiagnosticAlertDesignData(
            AlertSeverity.Info,
            string.Format(
                CultureInfo.CurrentCulture,
                LocalizationResourceReader.GetString(ResourceBaseName, "newDiagnosticsAlert_title"),
                3),
            LocalizationResourceReader.GetString(ResourceBaseName, "newDiagnosticsAlert_message"),
            [
                LocalizationResourceReader.GetString(ResourceBaseName, "newDiagnosticsAlert_enable"),
                LocalizationResourceReader.GetString(ResourceBaseName, "newDiagnosticsAlert_later"),
            ],
            "1 / 3");

    /// <summary>Gets whether the pane has an inline alert to show.</summary>
    public bool HasAlerts => CurrentAlert is not null;

    /// <summary>Gets or sets whether the preview checks are shown.</summary>
    public bool IsPreviewModeEnabled { get; set; } = true;

    /// <summary>Gets the localized title of the settings popup.</summary>
    public string SettingsTitle => LocalizationResourceReader.GetString(ResourceBaseName, "settings_title");

    /// <summary>Gets the localized description of the settings popup.</summary>
    public string SettingsDescription => LocalizationResourceReader.GetString(ResourceBaseName, "settings_description");

    /// <summary>Gets the localized label of the preview mode switch.</summary>
    public string PreviewModeText => LocalizationResourceReader.GetString(ResourceBaseName, "previewMode_text");

    /// <summary>Gets the localized text of the diagnostics counter.</summary>
    public string DiagnosticsText => LocalizationResourceReader.GetString(ResourceBaseName, "diagnostics_text");

    /// <summary>Gets the localized placeholder of the search box.</summary>
    public string SearchText => LocalizationResourceReader.GetString(ResourceBaseName, "search_text");

    /// <summary>Gets the localized search tooltip description.</summary>
    public string SearchDescription => LocalizationResourceReader.GetString(ResourceBaseName, "search_description");

    /// <summary>Gets the localized title of the match case button.</summary>
    public string MatchCaseText => LocalizationResourceReader.GetString(ResourceBaseName, "matchCase_text");

    /// <summary>Gets the localized tooltip description of the match case button.</summary>
    public string MatchCaseDescription => LocalizationResourceReader.GetString(ResourceBaseName, "matchCase_description");

    /// <summary>Gets the localized title of the whole word button.</summary>
    public string MatchWholeWordText => LocalizationResourceReader.GetString(ResourceBaseName, "matchWholeWord_text");

    /// <summary>Gets the localized tooltip description of the whole word button.</summary>
    public string MatchWholeWordDescription => LocalizationResourceReader.GetString(ResourceBaseName, "matchWholeWord_description");

    /// <summary>Gets the localized documentation tooltip title.</summary>
    public string OpenHelpText => LocalizationResourceReader.GetString(ResourceBaseName, "openHelp_text");

    /// <summary>Gets the localized documentation tooltip description.</summary>
    public string OpenHelpDescription => LocalizationResourceReader.GetString(ResourceBaseName, "openHelp_description");

    /// <summary>Gets the localized configuration folder tooltip title.</summary>
    public string OpenConfigurationFolderTitle => LocalizationResourceReader.GetString(ResourceBaseName, "openConfigurationFolder_title");

    /// <summary>Gets the localized configuration folder tooltip description.</summary>
    public string OpenConfigurationFolderDescription => LocalizationResourceReader.GetString(ResourceBaseName, "openConfigurationFolder_description");

    /// <summary>Gets the localized reset settings tooltip title.</summary>
    public string ResetSettingsText => LocalizationResourceReader.GetString(ResourceBaseName, "resetSettings_text");

    /// <summary>Gets the localized reset settings tooltip description.</summary>
    public string ResetSettingsDescription => LocalizationResourceReader.GetString(ResourceBaseName, "resetSettings_description");

    /// <summary>Gets the localized filter popup tooltip title.</summary>
    public string MoreFiltersTitle => LocalizationResourceReader.GetString(ResourceBaseName, "moreFilters_title");

    /// <summary>Gets the localized filter popup tooltip description.</summary>
    public string MoreFiltersDescription => LocalizationResourceReader.GetString(ResourceBaseName, "moreFilters_description");

    /// <summary>Gets the popup that hides and shows the data columns of the table.</summary>
    public TableColumnsDesignData Columns { get; }

    /// <summary>Gets the localized column popup tooltip title.</summary>
    public string ColumnsTitle => LocalizationResourceReader.GetString(ResourceBaseName, "columns_title");

    /// <summary>Gets the localized column popup tooltip description.</summary>
    public string ColumnsDescription => LocalizationResourceReader.GetString(ResourceBaseName, "columns_description");

    /// <summary>Gets the localized text of the show-all-columns action.</summary>
    public string ResetColumnsText => LocalizationResourceReader.GetString(ResourceBaseName, "resetColumns_text");

    /// <summary>Gets the localized text of the check all action.</summary>
    public string CheckAllText => LocalizationResourceReader.GetString(ResourceBaseName, "checkAll_text");

    /// <summary>Gets the localized description of the check all action.</summary>
    public string CheckAllDescription => LocalizationResourceReader.GetString(ResourceBaseName, "checkAll_description");

    /// <summary>Gets the localized text of the uncheck all action.</summary>
    public string UncheckAllText => LocalizationResourceReader.GetString(ResourceBaseName, "uncheckAll_text");

    /// <summary>Gets the localized description of the uncheck all action.</summary>
    public string UncheckAllDescription => LocalizationResourceReader.GetString(ResourceBaseName, "uncheckAll_description");

    /// <summary>Gets the localized text of the check visible action.</summary>
    public string CheckVisibleText => LocalizationResourceReader.GetString(ResourceBaseName, "checkVisible_text");

    /// <summary>Gets the localized description of the check visible action.</summary>
    public string CheckVisibleDescription => LocalizationResourceReader.GetString(ResourceBaseName, "checkVisible_description");

    /// <summary>Gets the localized text of the uncheck visible action.</summary>
    public string UncheckVisibleText => LocalizationResourceReader.GetString(ResourceBaseName, "uncheckVisible_text");

    /// <summary>Gets the localized description of the uncheck visible action.</summary>
    public string UncheckVisibleDescription => LocalizationResourceReader.GetString(ResourceBaseName, "uncheckVisible_description");

    /// <summary>Gets the localized text of the invert all action.</summary>
    public string InvertAllText => LocalizationResourceReader.GetString(ResourceBaseName, "invertAll_text");

    /// <summary>Gets the localized description of the invert all action.</summary>
    public string InvertAllDescription => LocalizationResourceReader.GetString(ResourceBaseName, "invertAll_description");

    /// <summary>Gets the localized text of the invert visible action.</summary>
    public string InvertVisibleText => LocalizationResourceReader.GetString(ResourceBaseName, "invertVisible_text");

    /// <summary>Gets the localized description of the invert visible action.</summary>
    public string InvertVisibleDescription => LocalizationResourceReader.GetString(ResourceBaseName, "invertVisible_description");

    /// <summary>Gets the localized header of the active column.</summary>
    public string IsActiveHeader => LocalizationResourceReader.GetString(ResourceBaseName, "isActive_header");

    /// <summary>Gets the localized tooltip description of the active column.</summary>
    public string IsActiveDescription => LocalizationResourceReader.GetString(ResourceBaseName, "isActive_description");

    /// <summary>Gets the localized header of the code column.</summary>
    public string CodeHeader => LocalizationResourceReader.GetString(ResourceBaseName, "code_header");

    /// <summary>Gets the localized header of the severity column.</summary>
    public string SeverityHeader => LocalizationResourceReader.GetString(ResourceBaseName, "severity_header");

    /// <summary>Gets the localized tooltip description of the severity column.</summary>
    public string SeverityDescription => LocalizationResourceReader.GetString(ResourceBaseName, "severity_description");

    /// <summary>Gets the localized header of the description column.</summary>
    public string DescriptionHeader => LocalizationResourceReader.GetString(ResourceBaseName, "description_header");

    /// <summary>Gets the localized header of the tags column.</summary>
    public string TagsHeader => LocalizationResourceReader.GetString(ResourceBaseName, "tags_header");

    /// <summary>Gets the localized tooltip description of the tags column.</summary>
    public string TagsDescription => LocalizationResourceReader.GetString(ResourceBaseName, "tags_description");

    /// <summary>Gets the localized header of the last-run column.</summary>
    public string LastRunHeader => LocalizationResourceReader.GetString(ResourceBaseName, "lastRun_header");

    /// <summary>Gets the localized tooltip description of the last-run column.</summary>
    public string LastRunDescription => LocalizationResourceReader.GetString(ResourceBaseName, "lastRun_description");

    /// <summary>Gets the localized tooltip title of the row documentation button.</summary>
    public string OpenDocumentationText => LocalizationResourceReader.GetString(ResourceBaseName, "openDocumentation_text");

    /// <summary>Gets the localized tooltip title of the row configuration button.</summary>
    public string OpenConfigurationTitleText => LocalizationResourceReader.GetString(ResourceBaseName, "openConfigurationTitle_text");

    /// <summary>Gets the localized tooltip description of the row configuration button.</summary>
    public string OpenConfigurationDescriptionText => LocalizationResourceReader.GetString(ResourceBaseName, "openConfigurationDescription_text");
}

/// <summary>Provides a representative target-type filter of <see cref="Views.DiagnosticListView"/>.</summary>
internal sealed class DiagnosticFilterDesignData(bool isActive, int count, string label)
{
    /// <summary>Gets or sets whether the filter lets its rows through.</summary>
    public bool IsActive { get; set; } = isActive;

    /// <summary>Gets the number of rows matching the filter.</summary>
    public int Count { get; } = count;

    /// <summary>Returns the counted display text of the filter.</summary>
    public override string ToString() => $"{Count} {label}";
}

/// <summary>Provides a representative diagnostic row of <see cref="Views.DiagnosticListView"/>.</summary>
internal sealed class DiagnosticRowDesignData
{
    private const string ResourceBaseName =
        "Revit.Linter.Localization.DiagnosticListPresenter.ViewModels.DiagnosticListViewModel";

    /// <summary>Gets the code of the diagnostic.</summary>
    public required string Code { get; init; }

    /// <summary>Gets the description of the diagnostic.</summary>
    public required string Description { get; init; }

    /// <summary>Gets the description parts shown in the row, where a link is a hyperlink.</summary>
    public IReadOnlyList<ReportTextPart> DescriptionParts { get; init; } = [];

    /// <summary>Gets or sets the severity of the diagnostic.</summary>
    public required DiagnosticSeverity Severity { get; set; }

    /// <summary>Gets or sets whether the diagnostic is turned on.</summary>
    public bool IsActive { get; set; }

    /// <summary>Gets whether the diagnostic has a configuration file.</summary>
    public bool HasConfiguration { get; init; }

    /// <summary>Gets whether the row can return its check to the values that ship with the product.</summary>
    public bool CanResetToDefaults { get; init; }

    /// <summary>Gets whether the row can delete the rule that declares its check.</summary>
    public bool CanDelete { get; init; }

    /// <summary>Gets whether the configuration menu shows any check-level action.</summary>
    public bool HasRowActions => CanResetToDefaults || CanDelete;

    /// <summary>Gets the tags of the diagnostic.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>Gets whether the diagnostic appeared after the user's last start.</summary>
    public bool IsNew { get; init; }

    /// <summary>Gets whether the diagnostic is still in preview.</summary>
    public bool IsPreview { get; init; }

    /// <summary>Gets the localized explanation of the dot that marks a new diagnostic.</summary>
    public string NewBadgeDescription => LocalizationResourceReader.GetString(ResourceBaseName, "newBadge_description");

    /// <summary>Gets the localized explanation of the flask that marks a diagnostic in preview.</summary>
    public string PreviewBadgeDescription => LocalizationResourceReader.GetString(ResourceBaseName, "previewBadge_description");

    /// <summary>Gets the tags as one text, used to sort the column.</summary>
    public string TagsText => string.Join(", ", Tags);

    /// <summary>Gets the duration of the last full run shown in the row.</summary>
    public string LastRunDurationText { get; init; } = string.Empty;

    /// <summary>Gets the duration of the last full run in milliseconds, used to sort the column.</summary>
    public double LastRunDurationSortKey { get; init; } = -1;

    /// <summary>Gets whether the diagnostic is obsolete.</summary>
    public bool IsObsolete { get; init; }

    /// <summary>Gets the explanation shown when the diagnostic is obsolete.</summary>
    public string ObsoleteDescription { get; init; } = string.Empty;

    /// <summary>Gets the command that opens the help link the description carries.</summary>
    public ICommand OpenDescriptionLinkCommand { get; } = new RelayCommand<string>(_ => { });

    /// <summary>Gets the command that opens the configuration of the diagnostic.</summary>
    public ICommand OpenConfigurationCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that shows the Windows "Open with" dialog for the configuration.</summary>
    public ICommand OpenConfigurationWithCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the configuration in Notepad.</summary>
    public ICommand OpenConfigurationInNotepadCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that shows the configuration selected in File Explorer.</summary>
    public ICommand RevealConfigurationInExplorerCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that returns the check to the values that ship with the product.</summary>
    public ICommand ResetToDefaultsCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that deletes the rule that declares the check.</summary>
    public ICommand DeleteDiagnosticCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the documentation of the diagnostic.</summary>
    public ICommand OpenDocumentationCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the localized menu label that opens the configuration with its associated application.</summary>
    public string OpenConfigurationText => LocalizationResourceReader.GetString(ResourceBaseName, "openConfiguration_text");

    /// <summary>Gets the localized menu label that shows the Windows "Open with" dialog.</summary>
    public string OpenConfigurationWithText => LocalizationResourceReader.GetString(ResourceBaseName, "openConfigurationWith_text");

    /// <summary>Gets the localized menu label that opens the configuration in Notepad.</summary>
    public string OpenConfigurationInNotepadText => LocalizationResourceReader.GetString(ResourceBaseName, "openConfigurationInNotepad_text");

    /// <summary>Gets the localized menu label that shows the configuration in File Explorer.</summary>
    public string RevealConfigurationInExplorerText => LocalizationResourceReader.GetString(ResourceBaseName, "revealConfigurationInExplorer_text");

    /// <summary>Gets the localized menu label that returns the check to the values that ship with the product.</summary>
    public string ResetToDefaultsText => LocalizationResourceReader.GetString(ResourceBaseName, "resetToDefaults_text");

    /// <summary>Gets the localized menu label that deletes the rule that declares the check.</summary>
    public string DeleteDiagnosticText => LocalizationResourceReader.GetString(ResourceBaseName, "deleteDiagnostic_text");
}
