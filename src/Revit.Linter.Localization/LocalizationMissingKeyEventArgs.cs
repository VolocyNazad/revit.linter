using System.Globalization;

namespace Revit.Linter.Localization;

/// <summary>
/// Provides data for <see cref="LocalizationResourceReader.MissingKey"/> when a resource key is not found
/// in any culture or in the neutral resource.
/// </summary>
/// <param name="resourceBaseName">The fully qualified base name of the searched resource set.</param>
/// <param name="key">The resource key that was not found.</param>
/// <param name="culture">The UI culture that was active during the lookup.</param>
public sealed class LocalizationMissingKeyEventArgs(
    string resourceBaseName,
    string key,
    CultureInfo culture) : EventArgs
{
    /// <summary>Gets the fully qualified base name of the searched resource set.</summary>
    public string ResourceBaseName { get; } = resourceBaseName;

    /// <summary>Gets the resource key that was not found.</summary>
    public string Key { get; } = key;

    /// <summary>Gets the UI culture that was active during the lookup.</summary>
    public CultureInfo Culture { get; } = culture;
}
