using Revit.Linter.DiagnosticListPresenter.ViewModels;
using Revit.Linter.Presentation.Services;
using Revit.Linter.ReportMessaging;

namespace Revit.Linter.DiagnosticListPresenter.Services;

/// <summary>Builds the title and message of an alert that names newly offered checks.</summary>
/// <remarks>
/// A single check is named in the title. Several checks keep the title short with their count and list each
/// check in the message, one check per line, so the alert view can fold the list after the first three lines.
/// </remarks>
internal static class NewDiagnosticAlertFormatter
{
    /// <summary>Builds the offer of new regular checks.</summary>
    /// <param name="checks">The offered checks in display order.</param>
    /// <returns>The title and message of the alert.</returns>
    public static DiagnosticAlertContent FormatOffer(IReadOnlyList<NewDiagnosticCheckItem> checks) =>
        Format(
            checks,
            DiagnosticListViewModel.Strings.NewDiagnosticsAlertTitleOne,
            DiagnosticListViewModel.Strings.FormatNewDiagnosticsAlertTitle,
            DiagnosticListViewModel.Strings.NewDiagnosticsAlertMessageOne,
            DiagnosticListViewModel.Strings.NewDiagnosticsAlertMessage);

    /// <summary>Builds the offer to enable the preview mode for new preview checks.</summary>
    /// <param name="checks">The offered preview checks in display order.</param>
    /// <returns>The title and message of the alert.</returns>
    public static DiagnosticAlertContent FormatPreviewOffer(IReadOnlyList<NewDiagnosticCheckItem> checks) =>
        Format(
            checks,
            DiagnosticListViewModel.Strings.PreviewAlertTitleOne,
            DiagnosticListViewModel.Strings.FormatPreviewAlertTitle,
            DiagnosticListViewModel.Strings.PreviewAlertMessageOne,
            DiagnosticListViewModel.Strings.PreviewAlertMessage);

    /// <summary>Builds the warning about preview checks that run because the preview mode is on.</summary>
    /// <param name="checks">The new preview checks in display order.</param>
    /// <returns>The title and message of the alert.</returns>
    public static DiagnosticAlertContent FormatPreviewWarning(IReadOnlyList<NewDiagnosticCheckItem> checks) =>
        Format(
            checks,
            DiagnosticListViewModel.Strings.PreviewWarningTitleOne,
            DiagnosticListViewModel.Strings.FormatPreviewWarningTitle,
            DiagnosticListViewModel.Strings.PreviewWarningMessageOne,
            DiagnosticListViewModel.Strings.PreviewWarningMessage);

    private static DiagnosticAlertContent Format(
        IReadOnlyList<NewDiagnosticCheckItem> checks,
        string oneTitle,
        Func<object?, string> formatManyTitle,
        string oneMessage,
        string manyMessage)
    {
        if (checks.Count == 0) return new(formatManyTitle(0), manyMessage);
        string title = checks.Count == 1 ? oneTitle : formatManyTitle(checks.Count);
        string lead = checks.Count == 1 ? oneMessage : manyMessage;
        string message = string.Join(
            Environment.NewLine,
            new[] { lead }.Concat(checks.Select(FormatItem)));
        return new(title, message);
    }

    private static string FormatItem(NewDiagnosticCheckItem check)
    {
        string description = ReportMessageParser.BuildPlainText(
            DiagnosticDescriptionParser.Parse(check.Description));
        return string.IsNullOrWhiteSpace(description)
            ? check.Code
            : DiagnosticListViewModel.Strings.FormatNewDiagnosticsAlertItem(check.Code, description);
    }
}

/// <summary>Names one check offered by the alert.</summary>
/// <param name="Code">The stable diagnostic code.</param>
/// <param name="Description">The localized diagnostic description; may be empty.</param>
internal sealed record NewDiagnosticCheckItem(string Code, string Description);

/// <summary>Holds the localized title and message of an alert.</summary>
/// <param name="Title">The short heading.</param>
/// <param name="Message">The explanation under the heading.</param>
internal sealed record DiagnosticAlertContent(string Title, string Message);
