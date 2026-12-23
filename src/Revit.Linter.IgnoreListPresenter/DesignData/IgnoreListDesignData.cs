#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using Revit.Linter.IgnoreListPresenter.ViewModels;
using Revit.Linter.Presentation.DesignData;
using System.Windows.Data;
using System.Windows.Input;

namespace Revit.Linter.IgnoreListPresenter.DesignData;

/// <summary>Provides representative sample values for <see cref="Views.IgnoreListView"/> in the XAML designer.</summary>
internal sealed class IgnoreListDesignData : PaneDesignDataBase
{
    private const string SampleDocumentTitle = "Sample Project - Architecture.rvt";

    /// <summary>Initializes the sample ignore entries and the collection view the grid renders.</summary>
    public IgnoreListDesignData()
    {
        List<IgnoreListItemViewModel> rows =
        [
            new()
            {
                Code = "DOC001",
                ScopeText = IgnoreListViewModel.Strings.ScopeElementText,
                TargetText = "Basic Wall: Generic - 200mm",
                HasLiveElement = true,
                ElementIdValue = 1234567,
                DocumentTitle = SampleDocumentTitle,
            },
            new()
            {
                Code = "DOC002",
                ScopeText = IgnoreListViewModel.Strings.ScopeElementText,
                TargetText = IgnoreListViewModel.Strings.DeletedTargetText,
                IsMissing = true,
                DocumentTitle = SampleDocumentTitle,
            },
            new()
            {
                Code = "PRM001",
                ScopeText = IgnoreListViewModel.Strings.ScopeDocumentText,
                TargetText = SampleDocumentTitle,
                DocumentTitle = SampleDocumentTitle,
            },
        ];

        CollectionViewSource = new() { Source = rows };
        SelectedEntry = rows[0];
        Columns = new(
        [
            new(CodeHeader),
            new(ScopeHeader),
            new(IdHeader),
            new(TargetHeader),
        ]);
    }

    /// <summary>Gets the collection view the grid reads its rows from.</summary>
    public CollectionViewSource CollectionViewSource { get; }

    /// <summary>Gets or sets the row the grid shows as selected.</summary>
    public IgnoreListItemViewModel? SelectedEntry { get; set; }

    /// <summary>Gets the document whose ignore list the pane shows.</summary>
    public string ActiveDocumentTitle => SampleDocumentTitle;

    /// <summary>Gets the localized entry-count label of the toolbar.</summary>
    public string EntriesText => IgnoreListViewModel.Strings.EntriesText;

    /// <summary>Gets the localized refresh button text.</summary>
    public string RefreshText => IgnoreListViewModel.Strings.RefreshText;

    /// <summary>Gets the localized refresh tooltip description.</summary>
    public string RefreshDescription => IgnoreListViewModel.Strings.RefreshDescription;

    /// <summary>Gets the localized clear-all button text.</summary>
    public string ClearAllText => IgnoreListViewModel.Strings.ClearAllText;

    /// <summary>Gets the localized clear-all tooltip description.</summary>
    public string ClearAllDescription => IgnoreListViewModel.Strings.ClearAllDescription;

    /// <summary>Gets the localized documentation button text.</summary>
    public string OpenHelpText => IgnoreListViewModel.Strings.OpenHelpText;

    /// <summary>Gets the localized documentation tooltip description.</summary>
    public string OpenHelpDescription => IgnoreListViewModel.Strings.OpenHelpDescription;

    /// <summary>Gets the localized code column header.</summary>
    public string CodeHeader => IgnoreListViewModel.Strings.CodeHeader;

    /// <summary>Gets the localized scope column header.</summary>
    public string ScopeHeader => IgnoreListViewModel.Strings.ScopeHeader;

    /// <summary>Gets the localized identifier column header.</summary>
    public string IdHeader => IgnoreListViewModel.Strings.IdHeader;

    /// <summary>Gets the localized target column header.</summary>
    public string TargetHeader => IgnoreListViewModel.Strings.TargetHeader;

    /// <summary>Gets the localized show-entry button tooltip.</summary>
    public string ShowSelectedText => IgnoreListViewModel.Strings.ShowSelectedText;

    /// <summary>Gets the localized remove-entry button tooltip.</summary>
    public string RemoveSelectedText => IgnoreListViewModel.Strings.RemoveSelectedText;

    /// <summary>Gets the command that initializes the pane when the view is loaded.</summary>
    public ICommand InitializeCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that opens the pane documentation.</summary>
    public ICommand OpenHelpCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that reloads the ignore list.</summary>
    public ICommand RefreshCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that removes every ignore entry.</summary>
    public ICommand ClearAllCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that shows a row target in the model.</summary>
    public ICommand ShowSelectedCommand { get; } = new RelayCommand<object?>(_ => { });

    /// <summary>Gets the command that stops ignoring a row target.</summary>
    public ICommand RemoveSelectedCommand { get; } = new RelayCommand<object?>(_ => { });

    protected override string Localized(string key) =>
        IgnoreListViewModel.Strings.GetString(key);
}
