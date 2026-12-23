namespace Revit.Linter.ThemeManaging.Controls;

/// <summary>
/// Names the icons the add-in draws with <see cref="PathIcon"/>.
/// </summary>
public enum IconKind
{
    /// <summary>A circle with an exclamation mark: an error alert.</summary>
    AlertCircleOutline,

    /// <summary>A triangle with an exclamation mark: a warning alert.</summary>
    AlertOutline,

    /// <summary>A window frame: the active view.</summary>
    ApplicationOutline,

    /// <summary>Stacked empty check boxes: clear every check box.</summary>
    CheckboxMultipleBlankOutline,

    /// <summary>Stacked checked check boxes: set every check box.</summary>
    CheckboxMultipleOutline,

    /// <summary>A circle with a check mark: a success alert.</summary>
    CheckCircleOutline,

    /// <summary>A cross: close or dismiss.</summary>
    Close,

    /// <summary>A gear: settings.</summary>
    CogOutline,

    /// <summary>A chevron pointing down: next.</summary>
    ChevronDown,

    /// <summary>A chevron pointing left: previous.</summary>
    ChevronLeft,

    /// <summary>A chevron pointing right: next.</summary>
    ChevronRight,

    /// <summary>A chevron pointing up: previous.</summary>
    ChevronUp,

    /// <summary>A trash can: remove.</summary>
    Delete,

    /// <summary>An arrow leaving a frame: export.</summary>
    Export,

    /// <summary>An eye: show in the model.</summary>
    Eye,

    /// <summary>A funnel: filters.</summary>
    Filter,

    /// <summary>A flask: a built-in check that is still in preview.</summary>
    FlaskOutline,

    /// <summary>A folder with a tab: open the configuration folder.</summary>
    FolderOutline,

    /// <summary>A document with folded corner: open the defining file.</summary>
    FileDocumentOutline,

    /// <summary>Stacked documents: a check that covers several files.</summary>
    FileMultipleOutline,

    /// <summary>A list with check marks: check a set of files.</summary>
    FormatListChecks,

    /// <summary>A question mark in a circle: documentation.</summary>
    HelpCircleOutline,

    /// <summary>A letter i in a circle: an information alert.</summary>
    InformationOutline,

    /// <summary>A thermometer: the findings heat map.</summary>
    HeatMap,

    /// <summary>A heart: sponsor the author.</summary>
    HeartOutline,

    /// <summary>A lifebuoy: support.</summary>
    Lifebuoy,

    /// <summary>A light bulb: a fix is available.</summary>
    Lightbulb,

    /// <summary>A magnifier: search.</summary>
    Magnify,

    /// <summary>A route between markers: the practical tour.</summary>
    MapMarkerPath,

    /// <summary>Two bars: pause.</summary>
    Pause,

    /// <summary>A triangle pointing right: run.</summary>
    Play,

    /// <summary>A circular arrow: reload.</summary>
    Refresh,

    /// <summary>A launching rocket: getting started.</summary>
    RocketLaunchOutline,

    /// <summary>A gear with an arrow turning back: reset the settings to their defaults.</summary>
    SettingsReset,

    /// <summary>A four-pointed star: a diagnostic the user has not seen before.</summary>
    StarFourPoints,

    /// <summary>Two opposite arrows: invert.</summary>
    SwapHorizontal,

    /// <summary>A table with a circular arrow: reset the table view to its defaults.</summary>
    TableRefresh,

    /// <summary>A circular arrow with a clock face: check for updates.</summary>
    Update,

    /// <summary>Three vertical panels: the data columns of a table.</summary>
    ViewColumnOutline,

    /// <summary>Four panels of different sizes: the dockable panes.</summary>
    ViewDashboardOutline,
}
