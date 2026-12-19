using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Presentation.ViewModels;
using System.Windows.Input;

namespace Revit.Linter.Presentation.DesignData;

/// <summary>Provides the search and table-column controls shared by the pane design data.</summary>
public abstract class PaneDesignDataBase
{
    /// <summary>Gets or sets the search query of the pane; empty shows the search hint.</summary>
    public string SearchField { get; set; } = string.Empty;

    /// <summary>Gets the recent search texts offered below the search box.</summary>
    public IReadOnlyList<string> SearchHistory { get; } = ["fire", "#Project", "wall top"];

    /// <summary>Gets the search switches shown next to the search box.</summary>
    public SearchOptionsViewModel SearchOptions { get; } = new();

    /// <summary>Gets the localized search hint and tooltip title.</summary>
    public string SearchText => Localized("search_text");

    /// <summary>Gets the localized search tooltip description.</summary>
    public string SearchDescription => Localized("search_description");

    /// <summary>Gets the localized title of the match case button.</summary>
    public string MatchCaseText => Localized("matchCase_text");

    /// <summary>Gets the localized tooltip description of the match case button.</summary>
    public string MatchCaseDescription => Localized("matchCase_description");

    /// <summary>Gets the localized title of the whole word button.</summary>
    public string MatchWholeWordText => Localized("matchWholeWord_text");

    /// <summary>Gets the localized tooltip description of the whole word button.</summary>
    public string MatchWholeWordDescription => Localized("matchWholeWord_description");

    /// <summary>Gets the popup that hides and shows the data columns of the table.</summary>
    public TableColumnsDesignData Columns { get; protected set; } = null!;

    /// <summary>Gets the localized column popup tooltip title.</summary>
    public string ColumnsTitle => Localized("columns_title");

    /// <summary>Gets the localized column popup tooltip description.</summary>
    public string ColumnsDescription => Localized("columns_description");

    /// <summary>Gets the localized text of the show-all-columns action.</summary>
    public string ResetColumnsText => Localized("resetColumns_text");

    /// <summary>Gets the command that resets the table view to its defaults.</summary>
    public ICommand ResetViewCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the localized text of the reset-table-settings action.</summary>
    public string ResetViewText => Localized("resetView_text");

    /// <summary>Gets the localized description of the reset-table-settings action.</summary>
    public string ResetViewDescription => Localized("resetView_description");

    /// <summary>Reads one localized text of the pane.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>The localized text.</returns>
    protected abstract string Localized(string key);
}
