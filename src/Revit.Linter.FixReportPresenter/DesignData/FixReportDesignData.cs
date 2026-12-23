#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Behaviors;
using Revit.Linter.OpenedDocuments.Abstractions.Models;
using Revit.Linter.Presentation.DesignData;
using Revit.Linter.ReportMessaging;
using System.Windows.Data;
using System.Windows.Input;
using Revit.Linter.FixReportPresenter.ViewModels;
using Revit.Linter.OpenedDocuments;

namespace Revit.Linter.FixReportPresenter.DesignData;

/// <summary>Provides representative sample values for <see cref="Views.FixReportView"/> in the XAML designer.</summary>
internal sealed class FixReportDesignData : PaneDesignDataBase
{
    private const string SampleDocumentTitle = "Sample Project - Architecture.rvt";

    /// <summary>Initializes the sample fix rows and the collection view the grid renders.</summary>
    public FixReportDesignData()
    {
        string showElementToolTipFormat = FixReportViewModel.Strings.ShowElementToolTip;
        string expandListToolTip = FixReportViewModel.Strings.ExpandListToolTip;
        List<FixReportRowDesignData> rows =
        [
            new()
            {
                Code = "DOC001",
                MessageParts =
                [
                    new(ReportInlineType.Text, "Door "),
                    new(ReportInlineType.Hyperlink, "101", 1234567L),
                    new(ReportInlineType.Text, " has no mark; the fix sets it to 'D-101'."),
                ],
                ShowElementToolTipFormat = showElementToolTipFormat,
                ExpandListToolTip = expandListToolTip,
                DocumentTitle = SampleDocumentTitle,
                Created = DateTime.Now.AddHours(-2),
                CreatedText = "2 hours ago",
            },
            new()
            {
                Code = "PRM001",
                MessageParts =
                [
                    new(ReportInlineType.Text, "The required project parameter 'ADSK_ApartmentNumber' is missing."),
                ],
                ShowElementToolTipFormat = showElementToolTipFormat,
                ExpandListToolTip = expandListToolTip,
                DocumentTitle = SampleDocumentTitle,
                Created = DateTime.Now.AddDays(-1),
                CreatedText = "yesterday",
            },
        ];

        CollectionViewSource = new() { Source = rows };
        SelectedFixReport = rows[0];
        TargetDocumentTitle = SampleDocumentTitle;
        Columns = new(
        [
            new(CodeHeader),
            new(MessageHeader),
            new(DocumentHeader),
            new(CreatedHeader),
        ]);
    }

    /// <summary>Gets the opened-document selector shown in the filter popup.</summary>
    public OpenedDocumentsDesignData OpenedDocuments { get; } = new();

    /// <summary>Gets the collection view the grid reads its rows from.</summary>
    public CollectionViewSource CollectionViewSource { get; }

    /// <summary>Gets the clock the sample row ages are measured against.</summary>
    public DateTime AgeRefreshTime { get; } = DateTime.Now;

    /// <summary>Gets or sets the row the grid shows as selected.</summary>
    public FixReportRowDesignData? SelectedFixReport { get; set; }

    /// <summary>Gets or sets the document the table is filtered to; the sample title selects the first document.</summary>
    public string? TargetDocumentTitle { get; set; }

    /// <summary>Gets the localized fix-count label of the toolbar.</summary>
    public string FixesText => FixReportViewModel.Strings.FixesText;

    /// <summary>Gets the localized documentation button text.</summary>
    public string OpenHelpText => FixReportViewModel.Strings.OpenHelpText;

    /// <summary>Gets the localized documentation tooltip description.</summary>
    public string OpenHelpDescription => FixReportViewModel.Strings.OpenHelpDescription;

    /// <summary>Gets the localized document filter button text.</summary>
    public string DocumentText => FixReportViewModel.Strings.DocumentText;

    /// <summary>Gets the localized document filter tooltip description.</summary>
    public string DocumentDescription => FixReportViewModel.Strings.DocumentDescription;

    /// <summary>Gets the localized additional-filters button text.</summary>
    public string MoreFiltersTitle => FixReportViewModel.Strings.MoreFiltersTitle;

    /// <summary>Gets the localized additional-filters tooltip description.</summary>
    public string MoreFiltersDescription => FixReportViewModel.Strings.MoreFiltersDescription;

    /// <summary>Gets the localized code column header.</summary>
    public string CodeHeader => FixReportViewModel.Strings.CodeHeader;

    /// <summary>Gets the localized message column header.</summary>
    public string MessageHeader => FixReportViewModel.Strings.MessageHeader;

    /// <summary>Gets the localized document column header.</summary>
    public string DocumentHeader => FixReportViewModel.Strings.DocumentHeader;

    /// <summary>Gets the localized created column header.</summary>
    public string CreatedHeader => FixReportViewModel.Strings.CreatedHeader;

    /// <summary>Gets the command that initializes the pane when the view is loaded.</summary>
    public ICommand InitializeCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the pane documentation.</summary>
    public ICommand OpenHelpCommand { get; } = new RelayCommand(() => { });

    protected override string Localized(string key) =>
        FixReportViewModel.Strings.GetString(key);
}

/// <summary>Provides one representative fix-report row for the XAML designer.</summary>
internal sealed class FixReportRowDesignData : IHasDiagnosticCode
{
    /// <summary>Gets the diagnostic code of the fix.</summary>
    public required string Code { get; init; }

    /// <summary>Gets the rendered parts of the fix message.</summary>
    public required IReadOnlyList<ReportTextPart> MessageParts { get; init; }

    /// <summary>Gets the complete parts of the list the expander opened, or <see langword="null"/> until one is opened.</summary>
    public IReadOnlyList<ReportTextPart>? ExpandedListParts { get; init; }

    /// <summary>Gets or sets whether the expanded list popup is open.</summary>
    public bool IsListExpanded { get; set; }

    /// <summary>Gets the localized format of a hyperlink tooltip.</summary>
    public required string ShowElementToolTipFormat { get; init; }

    /// <summary>Gets the localized tooltip of the control that reveals a folded list.</summary>
    public required string ExpandListToolTip { get; init; }

    /// <summary>Gets the command that opens a folded list with all of its items.</summary>
    public ICommand ExpandListCommand { get; } = new RelayCommand<object?>(_ => { });

    /// <summary>Gets the command that marks the expanded list popup as closed.</summary>
    public ICommand CollapseListCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the title of the document the fix belongs to.</summary>
    public required string DocumentTitle { get; init; }

    /// <summary>Gets the creation time of the fix.</summary>
    public required DateTime Created { get; init; }

    /// <summary>Gets the relative creation time of the fix.</summary>
    public required string CreatedText { get; init; }

    /// <summary>Gets the plain message text used when the grid sorts the column.</summary>
    public string MessageText => string.Concat(MessageParts.Select(part => part.Text));

    /// <summary>Gets the command that shows a linked element in the model.</summary>
    public ICommand AccentElementCommand { get; } = new RelayCommand<object?>(_ => { });
}

/// <summary>Provides the document selector entries of the fix-report pane for the XAML designer.</summary>
internal sealed class OpenedDocumentsDesignData
{
    /// <summary>Gets the documents available in the selector, starting with the entry for all documents.</summary>
    public IReadOnlyList<OpenedDocument> Documents { get; } =
    [
        new OpenedDocument
        {
            Title = string.Empty,
            DisplayName = OpenedDocumentsTexts.AllDocumentsText,
        },
        new OpenedDocument { Title = "Sample Project - Architecture.rvt", DisplayName = "Sample Project - Architecture.rvt" },
        new OpenedDocument { Title = "Sample Project - Structure.rvt", DisplayName = "Sample Project - Structure.rvt" },
    ];
}
