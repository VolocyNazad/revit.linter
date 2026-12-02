using Revit.Linter.Localization;
using System.Globalization;

namespace Revit.Linter.PreviewFeaturesPresenter.Services;

/// <summary>Provides the localized texts the batch-check report writes for files it did not check.</summary>
/// <remarks>
/// The texts belong to the runner that decides a file is open, foreign or unreadable, and to the view model
/// that shows the same result in its list, so both read one resource file.
/// </remarks>
internal static class BatchCheckLocalizations
{
    private const string ResourceBaseName = "Revit.Linter.Localization.PreviewFeaturesPresenter.Services.BatchCheckLocalizations";

    /// <summary>Gets a localized text of the batch check.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="args">The values substituted into the text.</param>
    /// <returns>The localized text, or <paramref name="key"/> when no resource exists.</returns>
    public static string GetString(string key, params object?[] args)
        => string.Format(
            CultureInfo.CurrentCulture,
            LocalizationResourceReader.GetString(ResourceBaseName, key),
            args);
}
