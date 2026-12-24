namespace Revit.Linter.DiagnosticTriggerConfiguration.Validation;

/// <summary>Identifies one problem found while loading the trigger configuration.</summary>
public enum TriggerProblemCode
{
    /// <summary>The problem has no structured code and only carries a plain message.</summary>
    None,

    /// <summary>The trigger configuration file could not be read.</summary>
    FileUnreadable,

    /// <summary>The trigger configuration file contains invalid YAML.</summary>
    InvalidYaml,

    /// <summary>The trigger configuration file is empty.</summary>
    FileEmpty,

    /// <summary>The trigger configuration file declares an unsupported format version.</summary>
    FileVersionUnsupported,

    /// <summary>A trigger list entry is empty.</summary>
    TriggerEntryEmpty,

    /// <summary>A trigger has no name.</summary>
    TriggerNameMissing,

    /// <summary>Two triggers of one file share a name.</summary>
    DuplicateTriggerName,

    /// <summary>The checks list is empty.</summary>
    ChecksEmpty,

    /// <summary>The checks list contains an empty entry.</summary>
    ChecksEmptyEntry,

    /// <summary>The snooze duration is invalid.</summary>
    InvalidSnooze,

    /// <summary>The time window has no intervals.</summary>
    WindowNoIntervals,

    /// <summary>A time window interval needs a start or an end.</summary>
    WindowIntervalMissingBound,

    /// <summary>The start time of a time window interval is invalid.</summary>
    InvalidWindowFrom,

    /// <summary>The end time of a time window interval is invalid.</summary>
    InvalidWindowTo,

    /// <summary>The end time of a time window interval is not later than its start.</summary>
    WindowToNotLater,

    /// <summary>The report mode is unknown.</summary>
    UnknownReportMode,

    /// <summary>A report destination entry is empty.</summary>
    ReportDestinationEmpty,

    /// <summary>The report destination type is unknown.</summary>
    UnknownReportDestinationType,

    /// <summary>A local report destination has no path.</summary>
    ReportDestinationNoPath,

    /// <summary>An HTTP report destination has no URL.</summary>
    HttpReportDestinationNoUrl,

    /// <summary>The URL of an HTTP report destination is invalid.</summary>
    InvalidHttpReportUrl,

    /// <summary>The report format is unknown.</summary>
    UnknownReportFormat,

    /// <summary>The when condition mixes the shorthand and the group forms.</summary>
    WhenMixedShorthandAndGroup,

    /// <summary>The when mode is unknown.</summary>
    UnknownWhenMode,

    /// <summary>The when condition has a mode but no sources.</summary>
    WhenModeWithoutSources,

    /// <summary>The when condition declares both any and all.</summary>
    WhenBothAnyAndAll,

    /// <summary>The when condition is nested too deeply.</summary>
    WhenNestedTooDeep,

    /// <summary>A condition group is empty.</summary>
    WhenGroupEmpty,

    /// <summary>A trigger condition entry is empty.</summary>
    WhenConditionEmpty,

    /// <summary>The when condition contains too many conditions.</summary>
    WhenTooManyConditions,

    /// <summary>A nested condition declares both any and all.</summary>
    WhenConditionBothAnyAndAll,

    /// <summary>A nested condition mixes source fields with any or all.</summary>
    WhenConditionMixedFields,

    /// <summary>A trigger source has no type.</summary>
    SourceTypeMissing,

    /// <summary>The trigger source type is unknown.</summary>
    UnknownSourceType,

    /// <summary>A time source needs exactly one of interval or timeOfDay.</summary>
    TimeSourceNeedsIntervalOrTimeOfDay,

    /// <summary>The time interval is invalid.</summary>
    InvalidTimeInterval,

    /// <summary>The timeOfDay value is invalid.</summary>
    InvalidTimeOfDay,

    /// <summary>The missedUntil value is used without a timeOfDay source that runs missed occurrences.</summary>
    MissedUntilRequiresRunMissed,

    /// <summary>The missedUntil value is invalid.</summary>
    InvalidMissedUntil,

    /// <summary>The missedUntil value is not later than timeOfDay.</summary>
    MissedUntilNotLater,

    /// <summary>The days list contains an unknown day name.</summary>
    UnknownDayName,

    /// <summary>The trigger was skipped because it has no sources.</summary>
    SkippedNoSources,

    /// <summary>The trigger was skipped because its checks list is empty.</summary>
    SkippedChecksEmpty,

    /// <summary>The trigger was skipped because it has no report destinations.</summary>
    SkippedNoReportDestinations,

    /// <summary>The trigger cannot fire because an all group combines incompatible sources.</summary>
    SkippedImpossibleAll,

    /// <summary>The trigger was skipped because its document filter formula could not be compiled.</summary>
    SkippedInvalidDocumentFormula,

    /// <summary>The trigger was skipped because its time source could not be scheduled.</summary>
    SkippedInvalidTimeSource,
}
