using BenchmarkDotNet.Attributes;

namespace Revit.Linter.Benchmark.Benchmarks;

/// <summary>
/// Benchmarks the per-pair and per-query allocation overhead of the collision diagnostics.
/// </summary>
/// <remarks>
/// <c>Before</c> mirrors the current production code: an interpolated host-pair key, a <c>params</c>
/// argument joined with <c>string.Join</c>, a closure for the cache factory, and the enum-to-string
/// concatenation of <c>CollisionQuery.CacheName</c>. <c>After</c> uses a value-tuple key, a
/// direct dictionary lookup and precomputed query names.
/// </remarks>
public class CollisionAllocationBenchmarks
{
    private const string ArgumentSeparator = "\u001F";
    private const string CollisionPrefix = "collision-diagnostics:";
    private const long TargetBase = 100_000;
    private const long CandidateBase = 200_000;

    /// <summary>Gets or sets the number of pairs or queries in one operation.</summary>
    [Params(1_000)]
    public int Count { get; set; }

    private (long TargetId, long CandidateId)[] _pairs = null!;
    private Dictionary<string, int> _stringCache = null!;
    private Dictionary<(long, long), int> _tupleCache = null!;
    private CollisionQueryMirror[] _queries = null!;
    private string[] _staticNames = null!;

    [GlobalSetup]
    public void Setup()
    {
        _pairs = new (long, long)[Count];
        _stringCache = new Dictionary<string, int>(Count, StringComparer.Ordinal);
        _tupleCache = new Dictionary<(long, long), int>(Count);
        for (var index = 0; index < Count; index++)
        {
            (long targetId, long candidateId) = (TargetBase + index, CandidateBase + index);
            _pairs[index] = (targetId, candidateId);

            string pairKey = targetId < candidateId ? $"{targetId}:{candidateId}" : $"{candidateId}:{targetId}";
            string argument = string.Join(ArgumentSeparator, pairKey);
            _stringCache[argument] = 0;
            _tupleCache[(Math.Min(targetId, candidateId), Math.Max(targetId, candidateId))] = 0;
        }

        _queries = Enum.GetValues<CollisionQueryMirror>();
        _staticNames = [.. _queries.Select(StaticCacheName)];
    }

    [Benchmark(Baseline = true)]
    public int Before_PairKeyStringsAndClosure()
    {
        var hits = 0;
        for (var index = 0; index < _pairs.Length; index++)
        {
            (long targetId, long candidateId) = _pairs[index];
            string pairKey = targetId < candidateId ? $"{targetId}:{candidateId}" : $"{candidateId}:{targetId}";
            string argument = string.Join(ArgumentSeparator, pairKey);
            bool missed = false;
            int value = GetOrCreateCounted(_stringCache, argument, () =>
            {
                missed = true;
                return (int)targetId;
            });
            hits += value + (missed ? 1 : 0);
        }

        return hits;
    }

    [Benchmark]
    public int After_PairTupleKey()
    {
        var hits = 0;
        for (var index = 0; index < _pairs.Length; index++)
        {
            (long targetId, long candidateId) = _pairs[index];
            (long first, long second) = targetId < candidateId
                ? (targetId, candidateId)
                : (candidateId, targetId);
            if (_tupleCache.TryGetValue((first, second), out int value))
                hits += value;
        }

        return hits;
    }

    [Benchmark]
    public int Before_EnumCacheName()
    {
        var totalLength = 0;
        for (var index = 0; index < Count; index++)
        {
            CollisionQueryMirror query = _queries[index % _queries.Length];
            totalLength += (CollisionPrefix + query).Length;
        }

        return totalLength;
    }

    [Benchmark]
    public int After_StaticCacheName()
    {
        var totalLength = 0;
        for (var index = 0; index < Count; index++)
        {
            CollisionQueryMirror query = _queries[index % _queries.Length];
            totalLength += _staticNames[(int)query].Length;
        }

        return totalLength;
    }

    private static T GetOrCreateCounted<T>(
        Dictionary<string, T> cache, string key, Func<T> factory)
    {
        bool missed = false;
        T item = GetOrCreate(cache, key, () =>
        {
            missed = true;
            return factory();
        });
        _ = missed;
        return item;
    }

    private static T GetOrCreate<T>(Dictionary<string, T> cache, string key, Func<T> factory)
    {
        if (cache.TryGetValue(key, out T? value))
            return value;

        value = factory();
        cache[key] = value;
        return value;
    }

    private static string StaticCacheName(CollisionQueryMirror query) => query switch
    {
        CollisionQueryMirror.ElementBoundingBox => CollisionPrefix + nameof(CollisionQueryMirror.ElementBoundingBox),
        CollisionQueryMirror.ElementSolids => CollisionPrefix + nameof(CollisionQueryMirror.ElementSolids),
        CollisionQueryMirror.ConnectedElementIds => CollisionPrefix + nameof(CollisionQueryMirror.ConnectedElementIds),
        CollisionQueryMirror.InsulationAndLiningIdsByHost => CollisionPrefix + nameof(CollisionQueryMirror.InsulationAndLiningIdsByHost),
        CollisionQueryMirror.TargetElements => CollisionPrefix + nameof(CollisionQueryMirror.TargetElements),
        CollisionQueryMirror.ModelCategoryFilter => CollisionPrefix + nameof(CollisionQueryMirror.ModelCategoryFilter),
        CollisionQueryMirror.Groups => CollisionPrefix + nameof(CollisionQueryMirror.Groups),
        CollisionQueryMirror.SpatialIndex => CollisionPrefix + nameof(CollisionQueryMirror.SpatialIndex),
        CollisionQueryMirror.PairIntersects => CollisionPrefix + nameof(CollisionQueryMirror.PairIntersects),
        CollisionQueryMirror.LinkGroups => CollisionPrefix + nameof(CollisionQueryMirror.LinkGroups),
        CollisionQueryMirror.LinkGroupsByInstance => CollisionPrefix + nameof(CollisionQueryMirror.LinkGroupsByInstance),
        CollisionQueryMirror.LinkSpatialIndex => CollisionPrefix + nameof(CollisionQueryMirror.LinkSpatialIndex),
        CollisionQueryMirror.FamilyTreeRoots => CollisionPrefix + nameof(CollisionQueryMirror.FamilyTreeRoots),
        _ => throw new ArgumentOutOfRangeException(nameof(query), query, null),
    };

    private enum CollisionQueryMirror
    {
        ElementBoundingBox,
        ElementSolids,
        ConnectedElementIds,
        InsulationAndLiningIdsByHost,
        TargetElements,
        ModelCategoryFilter,
        Groups,
        SpatialIndex,
        PairIntersects,
        LinkGroups,
        LinkGroupsByInstance,
        LinkSpatialIndex,
        FamilyTreeRoots,
    }
}
