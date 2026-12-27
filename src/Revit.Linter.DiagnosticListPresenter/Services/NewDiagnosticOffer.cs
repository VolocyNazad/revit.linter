using Microsoft.Extensions.Logging;
using Revit.Linter.ConfigurationPath.Abstractions.Models;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Models;
using Revit.Linter.DiagnosticListPresenter.ViewModels;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using Toolkit.ValueStore.Abstractions;
using Revit.Linter.DiagnosticListPresenter.Abstractions.Models;
using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;

namespace Revit.Linter.DiagnosticListPresenter.Services;

/// <summary>Finds the built-in diagnostics that are new for the user and offers to enable them.</summary>
/// <remarks>
/// A diagnostic that the user has never seen starts disabled, so an update never changes what the product
/// checks without a decision. The offer is an inline alert in the Diagnostics pane; the same codes mark their
/// rows as new. The first start records the diagnostics of that start, so a fresh installation keeps the
/// product defaults.
/// <para>
/// A preview diagnostic follows the preview mode: while the mode is off it is hidden and does not run, and a
/// new one is offered together with the mode; while the mode is on it behaves like any other check, so a new
/// one runs and the pane only warns about it. A new preview check also carries the new mark while it is
/// visible, so its row shows the mark next to the preview icon until the user answers it in the list.
/// </para>
/// </remarks>
internal sealed class NewDiagnosticOffer(
    IDiagnosticCatalog catalog,
    IBuiltInDiagnosticStateProvider builtInStateProvider,
    IDiagnosticConfigurationWriter configurationWriter,
    IAlertService alertService,
    IPreviewMode previewMode,
    IValueStore<NewDiagnosticSettings> settingsStore,
    ILogger<NewDiagnosticOffer> logger) : INewDiagnosticOffer, IDisposable
{
    private const string AlertId = "new-diagnostics";
    private const string PreviewAlertId = "new-preview-diagnostics";
    private const string PreviewWarningId = "new-preview-diagnostics-warning";
    private readonly Lock _sync = new();
    private string[] _pendingCodes = [];
    private string[] _pendingPreviewCodes = [];
    private string[] _newPreviewCodes = [];
    private bool _disposed;

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyCollection<string> PendingCodes
    {
        get
        {
            lock (_sync)
                return _pendingCodes;
        }
    }

    /// <inheritdoc />
    public IReadOnlyCollection<string> NewCodes
    {
        get
        {
            lock (_sync)
                return Normalize(_pendingCodes.Concat(_newPreviewCodes));
        }
    }

    private IReadOnlyCollection<string> PendingPreviewCodes
    {
        get
        {
            lock (_sync)
                return _pendingPreviewCodes;
        }
    }

    private IReadOnlyCollection<string> NewPreviewCodes
    {
        get
        {
            lock (_sync)
                return _newPreviewCodes;
        }
    }

    /// <inheritdoc />
    public void OfferNewDiagnostics()
    {
        previewMode.Changed -= PreviewMode_Changed;
        previewMode.Changed += PreviewMode_Changed;
        try
        {
            Offer();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to offer the new diagnostics");
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
        }

        previewMode.Changed -= PreviewMode_Changed;
    }

    /// <inheritdoc />
    public void Acknowledge(IReadOnlyCollection<string> codes)
    {
        if (codes is null || codes.Count == 0) return;
        HashSet<string> answered = new(codes, StringComparer.Ordinal);

        string[] current = PendingCodes.ToArray();
        string[] remaining = current
            .Where(code => !answered.Contains(code))
            .ToArray();
        if (remaining.Length != current.Length)
        {
            try
            {
                settingsStore.Update(state => state.PendingCodes = remaining.ToList());
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to remember the answered new built-in diagnostics");
                return;
            }

            SetPendingCodes(remaining);
            if (remaining.Length == 0) alertService.Dismiss(AlertId);
            else ShowAlert(remaining);
        }

        // A preview check is answered by the row change, not by the preview mode offer.
        string[] preview = NewPreviewCodes.ToArray();
        string[] remainingPreview = preview
            .Where(code => !answered.Contains(code))
            .ToArray();
        if (remainingPreview.Length != preview.Length)
            SetNewPreviewCodes(remainingPreview);
    }

    /// <inheritdoc />
    public void Forget(IReadOnlyCollection<string> codes)
    {
        if (codes is null || codes.Count == 0) return;

        HashSet<string> forgotten = new(codes, StringComparer.Ordinal);
        try
        {
            settingsStore.Update(state => state.Forget(codes));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to forget the offered built-in diagnostics");
            return;
        }

        string[] remaining = PendingCodes.Where(code => !forgotten.Contains(code)).ToArray();
        if (remaining.Length != PendingCodes.Count)
        {
            SetPendingCodes(remaining);
            if (remaining.Length == 0) alertService.Dismiss(AlertId);
            else ShowAlert(remaining);
        }

        string[] remainingPreview = PendingPreviewCodes
            .Where(code => !forgotten.Contains(code))
            .ToArray();
        if (remainingPreview.Length != PendingPreviewCodes.Count)
        {
            SetPendingPreviewCodes(remainingPreview);
            if (remainingPreview.Length == 0) alertService.Dismiss(PreviewAlertId);
        }

        string[] remainingNewPreview = NewPreviewCodes
            .Where(code => !forgotten.Contains(code))
            .ToArray();
        if (remainingNewPreview.Length != NewPreviewCodes.Count)
            SetNewPreviewCodes(remainingNewPreview);
    }

    private void Offer()
    {
        NewDiagnosticSettings settings = settingsStore.CurrentValue;
        IReadOnlyList<BuiltInDiagnostic> builtIns = ReadBuiltInDiagnostics();
        NewDiagnosticOfferDecision decision = NewDiagnosticOfferPlanner.Create(
            builtIns.Select(diagnostic => diagnostic.Code),
            builtIns.Where(diagnostic => diagnostic.IsPreview).Select(diagnostic => diagnostic.Code),
            builtIns.Where(diagnostic => !diagnostic.IsEnabled).Select(diagnostic => diagnostic.Code),
            settings.KnownCodes,
            settings.PendingCodes,
            settings.PendingPreviewCodes,
            settings.PreviewIntroducedCodes,
            builtInStateProvider.OverriddenCodes,
            settings.Initialized,
            previewMode.IsEnabled);
        if (decision.IsFirstRun)
        {
            // An empty catalog is not a baseline: a transient failure must not turn every check into a
            // new one on the next start.
            if (decision.KnownCodes.Count > 0)
            {
                settingsStore.Update(state =>
                {
                    state.Initialized = true;
                    state.KnownCodes = decision.KnownCodes.ToList();
                    state.PendingCodes = [];
                    state.PendingPreviewCodes = [];
                    state.PreviewIntroducedCodes = [];
                });
            }

            SetPendingCodes([]);
            SetPendingPreviewCodes([]);
            SetNewPreviewCodes([]);
            return;
        }

        string[] toDisable = [.. decision.CodesToDisable, .. decision.PreviewCodesToDisable];
        if (toDisable.Length > 0) Disable(builtIns, toDisable);
        settingsStore.Update(state =>
        {
            state.Initialized = true;
            state.KnownCodes = decision.KnownCodes.ToList();
            state.PendingCodes = decision.PendingCodes.ToList();
            state.PendingPreviewCodes = decision.PendingPreviewCodes.ToList();
            state.PreviewIntroducedCodes = decision.PreviewIntroducedCodes.ToList();
        });
        SetPendingCodes(decision.PendingCodes);
        SetPendingPreviewCodes(decision.PendingPreviewCodes);
        SetNewPreviewCodes(decision.PendingPreviewCodes.Concat(decision.NewPreviewCodes));
        if (toDisable.Length > 0) catalog.Refresh();
        if (decision.ShowOffer)
        {
            ShowAlert(ToItems(builtIns, decision.PendingCodes));
            logger.LogInformation(
                "Offered {DiagnosticCount} new built-in diagnostics and left them disabled",
                decision.PendingCodes.Count);
        }

        if (decision.PromotedPreviewCodes.Count > 0)
        {
            logger.LogInformation(
                "Offered to enable {DiagnosticCount} diagnostics that left preview while disabled",
                decision.PromotedPreviewCodes.Count);
        }

        if (decision.ShowPreviewOffer)
        {
            ShowPreviewOffer(ToItems(builtIns, decision.PendingPreviewCodes));
            logger.LogInformation(
                "Offered to enable the preview mode for {DiagnosticCount} new preview diagnostics",
                decision.PendingPreviewCodes.Count);
        }
        else if (decision.ShowPreviewWarning)
        {
            ShowPreviewWarning(ToItems(builtIns, decision.NewPreviewCodes));
            logger.LogInformation(
                "New preview diagnostics are enabled by the preview mode: {DiagnosticCount}",
                decision.NewPreviewCodes.Count);
        }
    }

    private void Disable(IReadOnlyList<BuiltInDiagnostic> builtIns, IReadOnlyCollection<string> codes)
    {
        foreach (var file in builtIns
                     .Where(diagnostic => codes.Contains(diagnostic.Code, StringComparer.Ordinal))
                     .GroupBy(diagnostic => diagnostic.ConfigurationPath, StringComparer.OrdinalIgnoreCase))
        {
            configurationWriter.UpdateStates(
                file.Key,
                file.Select(diagnostic => new DiagnosticRuleStateUpdate(
                        diagnostic.Code,
                        DiagnosticRuleType.BuiltIn,
                        IsActive: false,
                        diagnostic.Severity,
                        IsHidden: false))
                    .ToArray());
        }
    }

    private void EnablePending()
    {
        string[] pending = PendingCodes.ToArray();
        if (pending.Length == 0) return;

        try
        {
            IReadOnlyList<BuiltInDiagnostic> builtIns = ReadBuiltInDiagnostics()
                .Where(diagnostic => pending.Contains(diagnostic.Code, StringComparer.Ordinal))
                .ToArray();
            foreach (var file in builtIns.GroupBy(
                         diagnostic => diagnostic.ConfigurationPath, StringComparer.OrdinalIgnoreCase))
            {
                configurationWriter.UpdateStates(
                    file.Key,
                    file.Select(diagnostic => new DiagnosticRuleStateUpdate(
                            diagnostic.Code,
                            DiagnosticRuleType.BuiltIn,
                            IsActive: true,
                            diagnostic.Severity,
                            IsHidden: false))
                        .ToArray());
            }

            settingsStore.Update(state => state.PendingCodes = []);
            SetPendingCodes([]);
            catalog.Refresh();
            logger.LogInformation(
                "Enabled {DiagnosticCount} new built-in diagnostics after the user accepted them",
                builtIns.Count);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to enable the new built-in diagnostics");
            ShowAlert(pending);
        }
    }

    private void DismissPending()
    {
        try
        {
            settingsStore.Update(state => state.PendingCodes = []);
            SetPendingCodes([]);
            logger.LogInformation("The new built-in diagnostics offer was closed");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to remember the dismissed new built-in diagnostics");
        }
    }

    private void EnablePreview()
    {
        try
        {
            previewMode.SetEnabled(true);
            settingsStore.Update(state => state.PendingPreviewCodes = []);
            SetPendingPreviewCodes([]);
            alertService.Dismiss(PreviewAlertId);
            logger.LogInformation("The user enabled the preview mode");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to enable the preview mode");
            ShowPreviewOffer(PendingPreviewCodes);
        }
    }

    private void DeclinePreview()
    {
        try
        {
            settingsStore.Update(state => state.PendingPreviewCodes = []);
            SetPendingPreviewCodes([]);
            logger.LogInformation("The user left the preview mode off");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to remember the declined preview diagnostics");
        }
    }

    private void PreviewMode_Changed(object? sender, EventArgs args)
    {
        if (!previewMode.IsEnabled) return;
        if (PendingPreviewCodes.Count == 0) return;

        try
        {
            settingsStore.Update(state => state.PendingPreviewCodes = []);
            SetPendingPreviewCodes([]);
            alertService.Dismiss(PreviewAlertId);
            logger.LogInformation("The preview mode was enabled outside the offer");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to answer the preview offer after the mode was enabled");
        }
    }

    private IReadOnlyList<BuiltInDiagnostic> ReadBuiltInDiagnostics()
    {
        using IDiagnosticCatalogSnapshotLease lease = catalog.AcquireSnapshot();
        DiagnosticCatalogSnapshot snapshot = lease.Snapshot;
        Dictionary<string, BuiltInDiagnostic> diagnostics = new(StringComparer.Ordinal);
        foreach ((string code, string description, DiagnosticSeverity severity, string? path, bool isPreview,
                     bool isEnabled) in
                 snapshot.ElementDiagnostics
                     .Where(registration => registration.RuleType is null)
                     .Select(registration => (
                         registration.Identity.Code,
                         registration.Identity.Description,
                         registration.State.Severity,
                         registration.ConfigurationPath,
                         IsPreview: registration.Identity.IsPreview,
                         registration.State.IsEnabled))
                     .Concat(snapshot.DocumentDiagnostics
                         .Where(registration => registration.RuleType is null)
                         .Select(registration => (
                             registration.Identity.Code,
                             registration.Identity.Description,
                             registration.State.Severity,
                             registration.ConfigurationPath,
                             IsPreview: registration.Identity.IsPreview,
                             registration.State.IsEnabled))))
        {
            if (string.IsNullOrWhiteSpace(code)) continue;
            if (!diagnostics.ContainsKey(code))
            {
                diagnostics[code] = new BuiltInDiagnostic(
                    code,
                    description,
                    severity,
                    path ?? builtInStateProvider.ConfigurationPath,
                    isPreview,
                    isEnabled);
            }
        }

        return diagnostics.Values.ToArray();
    }

    private static IReadOnlyList<NewDiagnosticCheckItem> ToItems(
        IReadOnlyList<BuiltInDiagnostic> builtIns,
        IReadOnlyCollection<string> codes)
    {
        Dictionary<string, BuiltInDiagnostic> byCode =
            builtIns.ToDictionary(diagnostic => diagnostic.Code, StringComparer.Ordinal);
        return codes
            .Select(code => byCode.TryGetValue(code, out BuiltInDiagnostic? diagnostic)
                ? new NewDiagnosticCheckItem(diagnostic.Code, diagnostic.Description)
                : new NewDiagnosticCheckItem(code, string.Empty))
            .ToArray();
    }

    private IReadOnlyList<NewDiagnosticCheckItem> ResolveItems(IReadOnlyCollection<string> codes)
    {
        try
        {
            return ToItems(ReadBuiltInDiagnostics(), codes);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to read the descriptions of the new built-in diagnostics");
            return codes.Select(code => new NewDiagnosticCheckItem(code, string.Empty)).ToArray();
        }
    }

    private void ShowAlert(IReadOnlyCollection<string> codes) =>
        ShowAlert(ResolveItems(codes));

    private void ShowAlert(IReadOnlyList<NewDiagnosticCheckItem> checks)
    {
        DiagnosticAlertContent content = NewDiagnosticAlertFormatter.FormatOffer(checks);
        // "Decide later" only hides the alert: the offer stays pending and returns on the next start.
        alertService.Show(AlertRequest.Info(AlertId, AlertPlacement.Diagnostics, content.Title, content.Message)
            .WithActions(
                new AlertAction(DiagnosticListViewModel.Strings.NewDiagnosticsAlertEnable, EnablePending),
                new AlertAction(DiagnosticListViewModel.Strings.NewDiagnosticsAlertLater))
            .WithDismiss(DismissPending));
    }

    private void ShowPreviewOffer(IReadOnlyCollection<string> codes) =>
        ShowPreviewOffer(ResolveItems(codes));

    private void ShowPreviewOffer(IReadOnlyList<NewDiagnosticCheckItem> checks)
    {
        DiagnosticAlertContent content = NewDiagnosticAlertFormatter.FormatPreviewOffer(checks);
        // The close button only hides the alert: the preview offer stays pending for the next start.
        alertService.Show(AlertRequest.Info(PreviewAlertId, AlertPlacement.Diagnostics, content.Title, content.Message)
            .WithActions(
                new AlertAction(DiagnosticListViewModel.Strings.PreviewAlertEnable, EnablePreview),
                new AlertAction(DiagnosticListViewModel.Strings.PreviewAlertDecline, DeclinePreview),
                new AlertAction(DiagnosticListViewModel.Strings.PreviewAlertLater)));
    }

    private void ShowPreviewWarning(IReadOnlyList<NewDiagnosticCheckItem> checks)
    {
        DiagnosticAlertContent content = NewDiagnosticAlertFormatter.FormatPreviewWarning(checks);
        alertService.Show(AlertRequest.Info(
            PreviewWarningId,
            AlertPlacement.Diagnostics,
            content.Title,
            content.Message));
    }

    private void SetPendingCodes(IEnumerable<string> codes)
    {
        string[] pending = Normalize(codes);
        lock (_sync)
            _pendingCodes = pending;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void SetPendingPreviewCodes(IEnumerable<string> codes)
    {
        string[] pending = Normalize(codes);
        lock (_sync)
            _pendingPreviewCodes = pending;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void SetNewPreviewCodes(IEnumerable<string> codes)
    {
        string[] newPreview = Normalize(codes);
        lock (_sync)
            _newPreviewCodes = newPreview;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static string[] Normalize(IEnumerable<string> codes) =>
        codes
        .Where(code => !string.IsNullOrWhiteSpace(code))
        .Distinct(StringComparer.Ordinal)
        .OrderBy(code => code, StringComparer.Ordinal)
        .ToArray();

    private sealed record BuiltInDiagnostic(
        string Code,
        string Description,
        DiagnosticSeverity Severity,
        string ConfigurationPath,
        bool IsPreview,
        bool IsEnabled);
}
