namespace Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;

/// <summary>Supplies the versions a report records as its environment.</summary>
/// <remarks>
/// Reading Revit versions needs the live context, while the report model must stay testable without a Revit
/// session. The seam keeps the Revit lookup in the composition layer and the report data in plain strings.
/// </remarks>
internal interface IReportEnvironment
{
    /// <summary>Gets the running Revit version number.</summary>
    string RevitVersion { get; }

    /// <summary>Gets the running Revit build number.</summary>
    string RevitBuild { get; }

    /// <summary>Gets the add-in version the report is exported from.</summary>
    string AddInVersion { get; }
}
