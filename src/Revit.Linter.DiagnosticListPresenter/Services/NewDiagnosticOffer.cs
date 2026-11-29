using Microsoft.Extensions.Logging;
using Revit.Linter.ConfigurationPath.Abstractions.Models;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Models;
using Revit.Linter.Localization;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using System.Globalization;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.DiagnosticListPresenter.Services;

/// <summary>Finds the built-in diagnostics that are new for the user and offers to enable them.</summary>
/// <remarks>
/// A diagnostic that the user has never seen starts disabled, so an update never changes what the product
/// checks without a decision. The offer is an inline alert in the Diagnostics pane; the same codes mark their
/// rows as new. The first start records the diagnostics of that start, so a fresh installation keeps the
/// product defaults.
/// </remarks>
internal sealed class NewDiagnosticOffer(
    IDiagnosticCatalog catalog,
    IBuiltInDiagnosticStateProvider builtInStateProvider,
    IDiagnosticConfigurationWriter configurationWriter,
    IAlertService alertService,
    IValueStore<NewDiagnosticSettings> settingsStore,
    ILogger<NewDiagnosticOffer> logger) : INewDiagnosticOffer
{
    private const string AlertId = "new-diagnostics";
    private const string ResourceBaseName =
        "Revit.Linter.Localization.DiagnosticListPresenter.ViewModels.DiagnosticListViewModel";
    private readonly object _sync = new();
    private string[] _pendingCodes = [];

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
    public void OfferNewDiagnostics()
    {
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
    public void Acknowledge(IReadOnlyCollection<string> codes)
    {
        if (codes is null || codes.Count == 0) return;

        string[] current = PendingCodes.ToArray();
        if (current.Length == 0) return;
        string[] remaining = current
            .Where(code => !codes.Contains(code, StringComparer.Ordinal))
            .ToArray();
        if (remaining.Length == current.Length) return;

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
        else ShowAlert(remaining.Length);
    }

    private void Offer()
    {
        NewDiagnosticSettings settings = settingsStore.CurrentValue;
        IReadOnlyList<BuiltInDiagnostic> builtIns = ReadBuiltInDiagnostics();
        NewDiagnosticOfferDecision decision = NewDiagnosticOfferPlanner.Create(
            builtIns.Select(diagnostic => diagnostic.Code),
            settings.KnownCodes,
            settings.PendingCodes,
            builtInStateProvider.OverriddenCodes,
            settings.Initialized);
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
                });
            }

            SetPendingCodes([]);
            return;
        }

        if (decision.CodesToDisable.Count > 0) Disable(builtIns, decision.CodesToDisable);
        settingsStore.Update(state =>
        {
            state.Initialized = true;
            state.KnownCodes = decision.KnownCodes.ToList();
            state.PendingCodes = decision.PendingCodes.ToList();
        });
        SetPendingCodes(decision.PendingCodes);
        if (decision.CodesToDisable.Count > 0) catalog.Refresh();
        if (decision.ShowOffer)
        {
            ShowAlert(decision.PendingCodes.Count);
            logger.LogInformation(
                "Offered {DiagnosticCount} new built-in diagnostics and left them disabled",
                decision.PendingCodes.Count);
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
            ShowAlert(pending.Length);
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

    private IReadOnlyList<BuiltInDiagnostic> ReadBuiltInDiagnostics()
    {
        using IDiagnosticCatalogSnapshotLease lease = catalog.AcquireSnapshot();
        DiagnosticCatalogSnapshot snapshot = lease.Snapshot;
        Dictionary<string, BuiltInDiagnostic> diagnostics = new(StringComparer.Ordinal);
        foreach ((string code, DiagnosticSeverity severity, string? path) in
                 snapshot.ElementDiagnostics
                     .Where(registration => registration.RuleType is null)
                     .Select(registration => (
                         registration.Identity.Code,
                         registration.State.Severity,
                         registration.ConfigurationPath))
                     .Concat(snapshot.DocumentDiagnostics
                         .Where(registration => registration.RuleType is null)
                         .Select(registration => (
                             registration.Identity.Code,
                             registration.State.Severity,
                             registration.ConfigurationPath))))
        {
            if (string.IsNullOrWhiteSpace(code)) continue;
            if (!diagnostics.ContainsKey(code))
                diagnostics[code] = new BuiltInDiagnostic(code, severity, path ?? builtInStateProvider.ConfigurationPath);
        }

        return diagnostics.Values.ToArray();
    }

    private void ShowAlert(int count)
    {
        string title = count == 1
            ? Text("newDiagnosticsAlert_titleOne")
            : string.Format(CultureInfo.CurrentCulture, Text("newDiagnosticsAlert_title"), count);
        string message = Text(count == 1
            ? "newDiagnosticsAlert_messageOne"
            : "newDiagnosticsAlert_message");
        // "Decide later" only hides the alert: the offer stays pending and returns on the next start.
        alertService.Show(new AlertRequest(
            AlertId,
            AlertPlacement.Diagnostics,
            AlertSeverity.Info,
            title,
            message,
            Text("newDiagnosticsAlert_enable"),
            SecondaryActionText: Text("newDiagnosticsAlert_later"),
            OnAction: EnablePending,
            OnDismiss: DismissPending));
    }

    private void SetPendingCodes(IEnumerable<string> codes)
    {
        string[] pending = codes
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToArray();
        lock (_sync)
            _pendingCodes = pending;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static string Text(string key) =>
        LocalizationResourceReader.GetString(ResourceBaseName, key);

    private sealed record BuiltInDiagnostic(string Code, DiagnosticSeverity Severity, string ConfigurationPath);
}
