using System.Diagnostics;
using Revit.Linter.DocumentQueries.Abstractions.Models;
using Revit.Linter.DocumentQueries.Abstractions.Services;
using Revit.Sugar;
using Revit.TransactionMemoryCache.Abstractions.Services;

namespace Revit.Linter.DocumentQueries.Infrastructure.Services;

internal sealed class DocumentQueryService(IRevitTransactionMemoryCache transactionMemoryCache)
    : IDocumentQueryService
{
    private readonly Dictionary<string, QueryCounter> _counters = new(StringComparer.Ordinal);
    private ElementFilter? _allElementsFilter;

    // Options is only an input to get_Geometry and is never mutated afterwards,
    // so one instance serves every default-geometry request. All queries run on
    // the Revit API thread, where the shared instance is never accessed concurrently.
    private static readonly Options DefaultGeometryOptions = new();

    public IReadOnlyList<Element> GetElements(Document document, View? view = null)
        => GetOrCreate<IReadOnlyList<Element>, (DocumentQueryService Self, Document Document, View? View)>(
            DocumentQueryKey.Create(document, DocumentQuery.Elements.CacheName(), view),
            (this, document, view),
            static state => state.Self.CreateElements(state.Document, state.View));

    public IReadOnlyList<TElement> GetElementsOfClass<TElement>(Document document)
        where TElement : Element
        => GetOrCreate<IReadOnlyList<TElement>, Document>(
            DocumentQueryKey.Create(
                document, DocumentQuery.ElementsOfClass.CacheName(), argument: typeof(TElement).FullName),
            document,
            static document => CreateElementsOfClass<TElement>(document));

    public IReadOnlyList<Element> GetElementTypes(Document document)
        => GetOrCreate<IReadOnlyList<Element>, Document>(
            DocumentQueryKey.Create(document, DocumentQuery.ElementTypes.CacheName()),
            document,
            static document => new FilteredElementCollector(document)
                .WhereElementIsElementType()
                .ToElements()
                .ToArray());

    // An element without geometry yields null, so this query bypasses the non-null guard of GetOrCreate.
    public GeometryElement? GetGeometry(Element element, View? view = null)
        => GetOrCreateCounted<GeometryElement, (Element Element, View? View)>(
            DocumentQueryKey.Create(
                element.Document, DocumentQuery.Geometry.CacheName(), view, element.Id),
            (element, view),
            static state => GetGeometryCore(state.Element, state.View)!);

    public TItem GetOrCreate<TItem>(DocumentQueryKey key, Func<TItem> factory)
        => GetOrCreate<TItem, Func<TItem>>(key, factory, static typedFactory => typedFactory());

    public TItem GetOrCreate<TItem, TState>(DocumentQueryKey key, TState state, Func<TState, TItem> factory)
    {
        TItem? item = GetOrCreateCounted(key, state, factory);
        if (item is null)
            throw new InvalidOperationException(
                $"The transaction cache produced no value for the '{key.Query}' query.");

        return item;
    }

    public IReadOnlyList<DocumentQueryStatistics> TakeStatistics()
    {
        DocumentQueryStatistics[] statistics = _counters
            .Select(pair => new DocumentQueryStatistics(
                pair.Key,
                pair.Value.Hits,
                pair.Value.Misses,
                pair.Value.MissTicks * 1000.0 / Stopwatch.Frequency))
            .OrderByDescending(item => item.MissMilliseconds)
            .ToArray();
        _counters.Clear();
        return statistics;
    }

    private TItem? GetOrCreateCounted<TItem, TState>(
        DocumentQueryKey key,
        TState state,
        Func<TState, TItem> factory)
    {
        if (transactionMemoryCache.TryGetValue<TItem>(key, out TItem? cached))
        {
            GetCounter(key.Query).Hits++;
            return cached;
        }

        long started = Stopwatch.GetTimestamp();
        TItem? item = transactionMemoryCache.GetOrCreate<TItem, TState>(key, state, factory);
        long missTicks = Stopwatch.GetTimestamp() - started;

        QueryCounter counter = GetCounter(key.Query);
        counter.Misses++;
        counter.MissTicks += missTicks;
        return item;
    }

    private QueryCounter GetCounter(string query)
    {
        if (_counters.TryGetValue(query, out QueryCounter? counter))
            return counter;

        counter = new QueryCounter();
        _counters[query] = counter;
        return counter;
    }

    private IReadOnlyList<Element> CreateElements(Document document, View? view)
        => CreateCollector(document, view)
            .WherePasses(_allElementsFilter ??= ElementFilterUtils.AllFilter())
            .ToElements()
            .ToArray();

    private static IReadOnlyList<TElement> CreateElementsOfClass<TElement>(Document document)
        where TElement : Element
        => new FilteredElementCollector(document)
            .OfClass(typeof(TElement))
            .Cast<TElement>()
            .ToArray();

    private static GeometryElement? GetGeometryCore(Element element, View? view)
        => element.get_Geometry(view is null ? DefaultGeometryOptions : new Options { View = view });

    private static FilteredElementCollector CreateCollector(Document document, View? view)
        => view is null
            ? new FilteredElementCollector(document)
            : new FilteredElementCollector(document, view.Id);

    private sealed class QueryCounter
    {
        public int Hits { get; set; }
        public int Misses { get; set; }
        public long MissTicks { get; set; }
    }
}