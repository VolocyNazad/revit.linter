namespace Revit.Linter.Core.Abstractions.Services;

/// <summary>Supplies the Revit and add-in versions of the running application.</summary>
/// <remarks>
/// Reading Revit versions needs the live context, while report models must stay testable without a Revit
/// session. The seam keeps the Revit lookup in the composition layer and exposes plain strings.
/// </remarks>
public interface IApplicationEnvironment
{
    /// <summary>Gets the running Revit version number.</summary>
    string RevitVersion { get; }

    /// <summary>Gets the running Revit build number.</summary>
    string RevitBuild { get; }

    /// <summary>Gets the running add-in version.</summary>
    string AddInVersion { get; }
}