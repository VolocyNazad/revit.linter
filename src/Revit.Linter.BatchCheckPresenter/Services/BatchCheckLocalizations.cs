using Revit.Linter.Localization;

namespace Revit.Linter.BatchCheckPresenter.Services;



/// <summary>Provides the localized texts the batch-check report writes for files it did not check.</summary>
/// <remarks>
/// The texts belong to the runner that decides a file is open, foreign or unreadable, and to the view model
/// that shows the same result in its list, so both read one resource file.
/// </remarks>
[GenerateLocalizedProperties]
internal static partial class BatchCheckLocalizations;
