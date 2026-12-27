using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Revit.Linter.DocumentQueries.Abstractions.Models;
using Revit.TransactionMemoryCache.Abstractions.Services;
using Revit.TransactionMemoryCache.Services;

namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

/// <summary>
/// Finds the values of a parameter that labels a dimension or an array that break the family: it
/// probes each such parameter in every family type and rolls every change back, so the family keeps
/// its state.
/// </summary>
/// <remarks>
/// A probe commits a transaction, because Revit validates a change only when the transaction ends;
/// the probes of one family type run inside a transaction group that is rolled back at the end, and
/// the probes of one parameter are rolled back before the next parameter is probed. The search
/// gallops from the current value and bisects every transition to the reporting precision, so a
/// range narrower than the search step can be missed, and it changes one parameter at a time, so a
/// family that breaks only when two parameters change together is not found. Because the search
/// still misses these cases, the check is in preview and runs only on an explicit request. A length
/// is tested from zero up, an angle in both directions, an array count in whole numbers, and a point
/// exactly at zero is not reported for a length or an angle. Every family type is probed for every
/// parameter, and each fragile pair gets its own row: the check does not stop at the first one. A
/// type whose checked values repeat an earlier type reuses that result instead of probing again.
/// </remarks>
internal sealed class FragileFamilyParametersDiagnostic(
    ILogger<FragileFamilyParametersDiagnostic> logger,
    IRevitTransactionMemoryCache? cache = null,
    IRevitTransactionMemoryCacheInitializer? cacheInitializer = null)
    : IElementDiagnostic, ICancellableElementDiagnostic
{
    public ElementDiagnosticId Identity => FragileFamilyParametersDiagnosticIdCollector.FragileFamilyParameters;

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
        => Execute(document, view, targetElement, CancellationToken.None);

    public IReadOnlyList<DiagnosticFeedback> Execute(
        Document document, View? view, Element targetElement, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The check changes the document and reverts the change, so a document that cannot be
        // changed is not probed at all.
        FamilyManager? manager = document.FamilyManager;
        if (manager is null || document.IsReadOnly)
        {
            logger.LogInformation(
                "SHRD0043 probe skipped in {DocumentTitle}: FamilyManager is {HasManager}, read-only is {IsReadOnly}",
                document.Title, manager is not null, document.IsReadOnly);
            return DiagnosticFeedbacks.Valid;
        }

        // The transaction cache drops the result when the document changes or another view becomes
        // active, so a second run without edits answers from the cache instead of probing again.
        // The probes commit transactions, which raise DocumentChanged and would cancel the cache
        // entry this run is about to store. The rollback restores the document, so the cache is
        // unsubscribed for the duration of the probes and subscribed back before the result is stored.
        IRevitTransactionMemoryCache transactionCache = cache ?? NullRevitTransactionMemoryCache.Instance;
        IRevitTransactionMemoryCacheInitializer lifecycle = ResolveCacheLifecycle();

        DocumentQueryKey cacheKey = CreateCacheKey(document);
        if (transactionCache.TryGetValue(cacheKey, out IReadOnlyList<DiagnosticFeedback>? cached))
        {
            cancellationToken.ThrowIfCancellationRequested();
            logger.LogInformation("SHRD0043 cached result in {DocumentTitle}", document.Title);
            return cached ?? DiagnosticFeedbacks.Valid;
        }

        lifecycle.Deinitialize();
        IReadOnlyList<DiagnosticFeedback> result;
        try
        {
            result = Compute(document, manager, cancellationToken);
        }
        finally
        {
            lifecycle.Initialize();
        }

        result = transactionCache.GetOrCreate<IReadOnlyList<DiagnosticFeedback>, IReadOnlyList<DiagnosticFeedback>>(
            cacheKey,
            result,
            static computedResult => computedResult) ?? DiagnosticFeedbacks.Valid;
        cancellationToken.ThrowIfCancellationRequested();
        return result;
    }

    private IRevitTransactionMemoryCacheInitializer ResolveCacheLifecycle() =>
        cacheInitializer ?? cache as IRevitTransactionMemoryCacheInitializer
        ?? NullRevitTransactionMemoryCache.Instance;

    private static DocumentQueryKey CreateCacheKey(Document document) => DocumentQueryKey.Create(
        document, "fragile-family-parameters:result", elementId: document.OwnerFamily.Id);

    private IReadOnlyList<DiagnosticFeedback> Compute(
        Document document, FamilyManager manager, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        bool wasModified = document.IsModified;
        LabeledParameterScan.Result scan = LabeledParameterScan.Collect(document);
        List<FamilyParameter> parameters = scan.Parameters;
        logger.LogInformation(
            "SHRD0043 candidates in {DocumentTitle}: dimensions {DimensionCount}, dimension labels refused " +
            "{RefusedDimensionCount}, arrays {ArrayCount}, array labels refused {RefusedArrayCount}, " +
            "excluded reporting {ReportingCount}, formula {FormulaCount}, read-only {ReadOnlyCount}, " +
            "instance candidates {InstanceCount}, " +
            "whole numbers {WholeNumberCount}, probed {CandidateCount} ({ParameterNames})",
            document.Title, scan.Dimensions, scan.RefusedDimensions, scan.Arrays, scan.RefusedArrays,
            scan.Reporting, scan.Formula, scan.ReadOnly, scan.InstanceCandidates, scan.WholeNumbers,
            parameters.Count,
            string.Join(", ", parameters.Select(parameter => FamilyParameterText.ReadName(parameter))));
        if (parameters.Count == 0) return DiagnosticFeedbacks.Valid;

        List<FamilyType> types = ReadNamedTypes(manager);
        logger.LogInformation(
            "SHRD0043 types in {DocumentTitle}: {TypeCount} ({TypeNames})",
            document.Title, types.Count, string.Join(", ", types.Select(type => type.Name)));
        if (types.Count == 0) return DiagnosticFeedbacks.Valid;

        ProbeRun run = new();
        List<DiagnosticFeedback> findings = ProbeTypes(document, manager, types, parameters, run, cancellationToken);

        logger.LogInformation(
            "SHRD0043 probe finished in {DocumentTitle}: {FindingCount} finding(s), {ProbeCount} probe(s), " +
            "{ElapsedMilliseconds:F0} ms in probes, document was modified {WasModified}, is modified now {IsModified}",
            document.Title, findings.Count, run.Probes, run.ElapsedMilliseconds,
            wasModified, document.IsModified);

        return findings.Count == 0 ? DiagnosticFeedbacks.Valid : findings;
    }

    // An unnamed type is the default one: the interface does not show it and no other check counts
    // it, so it takes part in no probe either.
    private static List<FamilyType> ReadNamedTypes(FamilyManager manager)
    {
        List<FamilyType> types = [];
        foreach (FamilyType type in manager.Types)
        {
            if (!string.IsNullOrWhiteSpace(type.Name)) types.Add(type);
        }

        return types;
    }

    private List<DiagnosticFeedback> ProbeTypes(
        Document document,
        FamilyManager manager,
        List<FamilyType> types,
        List<FamilyParameter> parameters,
        ProbeRun run,
        CancellationToken cancellationToken)
    {
        List<DiagnosticFeedback> findings = [];
        Units units = document.GetUnits();

        // Types whose checked parameter values are all equal behave the same way for the check, so
        // the first of them is probed and the result is reused for the rest.
        Dictionary<string, ProbeCacheEntry> probedByValues = [];
        foreach (FamilyType type in types)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string signature = ProbeSignature.Build(type, parameters);
            if (probedByValues.TryGetValue(signature, out ProbeCacheEntry cached))
            {
                FamilyParameterFindings.AddReused(findings, cached.Results, type, parameters, units);
                logger.LogInformation(
                    "SHRD0043 type {TypeName}: reused from {SourceTypeName}",
                    type.Name, cached.SourceTypeName);
                continue;
            }

            Dictionary<ElementId, RegionSearch> results =
                ProbeType(document, manager, type, parameters, findings, run, units, cancellationToken);
            probedByValues[signature] = new ProbeCacheEntry(type.Name, results);
        }

        return findings;
    }

    private Dictionary<ElementId, RegionSearch> ProbeType(
        Document document,
        FamilyManager manager,
        FamilyType type,
        List<FamilyParameter> parameters,
        List<DiagnosticFeedback> findings,
        ProbeRun run,
        Units units,
        CancellationToken cancellationToken)
    {
        Dictionary<ElementId, RegionSearch> results = [];

        // The current type is set once for the whole type: the group rollback returns it, and a
        // per-probe switch costs about a tenth of the probe time.
        using (TypeProbeSession session = new(document, manager, type, logger))
        {
            foreach (FamilyParameter parameter in parameters)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!ProbeDomain.TryCreate(parameter, out ProbeDomain? domain) || domain is null)
                {
                    logger.LogDebug(
                        "SHRD0043 {TypeName}.{ParameterName}: no probe domain, skipped",
                        type.Name, FamilyParameterText.ReadName(parameter));
                    continue;
                }

                double current = ProbeSignature.ReadValue(type, parameter) ?? 0;
                domain = domain with { Cap = Math.Max(domain.Cap, Math.Abs(current) * 2) };

                // The probes of this parameter are rolled back before the next one starts, so a
                // parameter left at a probed value cannot change how the next parameter behaves.
                BoundarySearch search = new(session, parameter, domain, cancellationToken);
                long started = Stopwatch.GetTimestamp();
                RegionSearch result;
                using (session.BeginParameterProbes())
                {
                    result = search.Run(current);
                }

                long elapsedTicks = Stopwatch.GetTimestamp() - started;
                run.AddProbes(search.Probes);
                run.AddTicks(elapsedTicks);
                results[parameter.Id] = result;

                logger.LogInformation(
                    "SHRD0043 {TypeName}.{ParameterName}: probes {ProbeCount}, elapsed {ElapsedMilliseconds:F0} ms, " +
                    "regions {RegionMap}",
                    type.Name, FamilyParameterText.ReadName(parameter), search.Probes,
                    elapsedTicks * 1000.0 / Stopwatch.Frequency, domain.DescribeRegions(result.Regions));
                logger.LogDebug(
                    "SHRD0043 {TypeName}.{ParameterName}: anchor {AnchorValue}, floor {FloorValue}, " +
                    "preprocessor calls {PreprocessorCalls}, incomplete {IsIncomplete}, trace {ProbeTrace}",
                    type.Name, FamilyParameterText.ReadName(parameter), domain.Format(current),
                    domain.Format(domain.Floor), search.PreprocessorCalls, search.Incomplete, result.Trace);
                if (search.Incomplete)
                {
                    logger.LogWarning(
                        "SHRD0043 {TypeName}.{ParameterName}: the probe budget is exhausted, the result is incomplete",
                        type.Name, FamilyParameterText.ReadName(parameter));
                }

                if (search.Unsupported)
                {
                    // Revit refused the parameter itself, not the value: the pair cannot be probed.
                    logger.LogDebug(
                        "SHRD0043 {TypeName}.{ParameterName}: the parameter cannot be set, skipped",
                        type.Name, FamilyParameterText.ReadName(parameter));
                    continue;
                }

                if (result.Regions.Count == 0) continue;

                findings.Add(FamilyParameterFindings.Create(type, parameter, result.Regions, units, domain));
                logger.LogInformation(
                    "SHRD0043 {TypeName}.{ParameterName}: fragile parameter found, the next parameter is probed",
                    type.Name, FamilyParameterText.ReadName(parameter));
            }

            run.AddTicks(session.SwitchTicks);
            logger.LogDebug(
                "SHRD0043 type {TypeName}: current type set in {SwitchMilliseconds:F0} ms",
                type.Name, session.SwitchTicks * 1000.0 / Stopwatch.Frequency);
        }

        return results;
    }

    private readonly record struct ProbeCacheEntry(
        string SourceTypeName, IReadOnlyDictionary<ElementId, RegionSearch> Results);

    private sealed class ProbeRun
    {
        public int Probes { get; private set; }

        public long Ticks { get; private set; }

        public double ElapsedMilliseconds => Ticks * 1000.0 / Stopwatch.Frequency;

        public void AddProbes(int probes) => Probes += probes;

        public void AddTicks(long ticks) => Ticks += ticks;
    }
}
