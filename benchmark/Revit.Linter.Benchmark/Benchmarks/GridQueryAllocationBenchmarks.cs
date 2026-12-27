using BenchmarkDotNet.Attributes;

namespace Revit.Linter.Benchmark.Benchmarks;

/// <summary>
/// Benchmarks the per-target query overhead of <c>BoundingBoxGridIndex</c>.
/// </summary>
/// <remarks>
/// Mirrors the production grid: the median cell size, the cell limit and the uncellable fallback are
/// kept the same. <c>Before</c> uses a reference entry, a <c>yield</c> query and a fresh
/// <c>HashSet</c> per query; <c>After</c> uses a struct entry, stamps for deduplication and a reusable
/// result list. Both return the same total candidate count.
/// </remarks>
public class GridQueryAllocationBenchmarks
{
    private const int MaxCellsPerEntry = 64;

    /// <summary>Gets or sets the number of indexed entries and queries in one operation.</summary>
    [Params(1_000)]
    public int Count { get; set; }

    private SyntheticBounds[] _queries = null!;
    private BeforeGrid _before = null!;
    private AfterGrid _after = null!;
    private readonly List<int> _results = [];

    [GlobalSetup]
    public void Setup()
    {
        _queries = new SyntheticBounds[Count];
        for (var index = 0; index < Count; index++)
        {
            double x = (index % 50) * 10.0;
            double y = ((index / 50) % 50) * 10.0;
            double z = (index / 2500) * 10.0;
            _queries[index] = new SyntheticBounds(x, y, z, x + 1.0, y + 1.0, z + 1.0);
        }

        _before = BeforeGrid.Build(_queries);
        _after = AfterGrid.Build(_queries);
    }

    [Benchmark(Baseline = true)]
    public int Before_IteratorAndHashSet()
    {
        var count = 0;
        foreach (SyntheticBounds query in _queries)
        {
            foreach (int _ in _before.Query(query))
                count++;
        }

        return count;
    }

    [Benchmark]
    public int After_ReusableListAndStamps()
    {
        var count = 0;
        foreach (SyntheticBounds query in _queries)
        {
            _after.Query(query, _results);
            count += _results.Count;
        }

        return count;
    }

    private readonly record struct CellRange(
        int MinX, int MaxX, int MinY, int MaxY, int MinZ, int MaxZ);

    private readonly record struct SyntheticBounds(
        double MinX, double MinY, double MinZ, double MaxX, double MaxY, double MaxZ)
    {
        private const double Tolerance = 1e-9;

        public bool MayOverlap(SyntheticBounds other) =>
            MinX <= other.MaxX + Tolerance && other.MinX <= MaxX + Tolerance &&
            MinY <= other.MaxY + Tolerance && other.MinY <= MaxY + Tolerance &&
            MinZ <= other.MaxZ + Tolerance && other.MinZ <= MaxZ + Tolerance;
    }

    private sealed class BeforeGrid
    {
        private readonly double _cellSize;
        private readonly Dictionary<(int X, int Y, int Z), List<Entry>> _cells = [];
        private readonly List<Entry> _uncellable = [];
        private readonly List<Entry> _all = [];

        private BeforeGrid(double cellSize)
        {
            _cellSize = cellSize;
        }

        public static BeforeGrid Build(SyntheticBounds[] elements)
        {
            List<Entry> entries = elements
                .Select((bounds, index) => new Entry(index, bounds))
                .ToList();
            var grid = new BeforeGrid(ComputeCellSize(entries));
            foreach (Entry entry in entries)
                grid.Insert(entry);
            return grid;
        }

        public IEnumerable<int> Query(SyntheticBounds box)
        {
            if (!TryGetCellRange(box, out CellRange range))
            {
                foreach (Entry entry in _all)
                    if (entry.Bounds.MayOverlap(box))
                        yield return entry.Id;
                yield break;
            }

            HashSet<int>? seen = null;
            for (var x = range.MinX; x <= range.MaxX; x++)
            for (var y = range.MinY; y <= range.MaxY; y++)
            for (var z = range.MinZ; z <= range.MaxZ; z++)
            {
                if (!_cells.TryGetValue((x, y, z), out List<Entry>? candidates)) continue;

                foreach (Entry entry in candidates)
                {
                    if (!entry.Bounds.MayOverlap(box)) continue;

                    seen ??= [];
                    if (seen.Add(entry.Id))
                        yield return entry.Id;
                }
            }

            foreach (Entry entry in _uncellable)
                if (entry.Bounds.MayOverlap(box))
                    yield return entry.Id;
        }

        private void Insert(Entry entry)
        {
            _all.Add(entry);
            if (!TryGetCellRange(entry.Bounds, out CellRange range))
            {
                _uncellable.Add(entry);
                return;
            }

            for (var x = range.MinX; x <= range.MaxX; x++)
            for (var y = range.MinY; y <= range.MaxY; y++)
            for (var z = range.MinZ; z <= range.MaxZ; z++)
            {
                var cell = (x, y, z);
                if (!_cells.TryGetValue(cell, out List<Entry>? bucket))
                    _cells[cell] = bucket = [];
                bucket.Add(entry);
            }
        }

        private bool TryGetCellRange(SyntheticBounds box, out CellRange range)
        {
            range = default;
            int minX = ToCell(box.MinX), maxX = ToCell(box.MaxX);
            int minY = ToCell(box.MinY), maxY = ToCell(box.MaxY);
            int minZ = ToCell(box.MinZ), maxZ = ToCell(box.MaxZ);
            if (maxX < minX || maxY < minY || maxZ < minZ) return false;

            long cellCount = (long)(maxX - minX + 1) * (maxY - minY + 1) * (maxZ - minZ + 1);
            if (cellCount is <= 0 or > MaxCellsPerEntry) return false;

            range = new CellRange(minX, maxX, minY, maxY, minZ, maxZ);
            return true;
        }

        private int ToCell(double value) => (int)Math.Floor(value / _cellSize);

        private static double ComputeCellSize(List<Entry> entries)
        {
            List<double> extents = new(entries.Count);
            foreach (Entry entry in entries)
            {
                SyntheticBounds box = entry.Bounds;
                double extent = Math.Max(
                    box.MaxX - box.MinX,
                    Math.Max(box.MaxY - box.MinY, box.MaxZ - box.MinZ));
                if (extent > 1e-6) extents.Add(extent);
            }

            if (extents.Count == 0) return 1.0;
            extents.Sort();
            double median = extents[extents.Count / 2];
            return median > 1e-6 ? median : 1.0;
        }

        private sealed record Entry(int Id, SyntheticBounds Bounds);
    }

    private sealed class AfterGrid
    {
        private readonly double _cellSize;
        private readonly Entry[] _entries;
        private readonly Dictionary<(int X, int Y, int Z), List<int>> _cells = [];
        private readonly List<int> _uncellable = [];
        private readonly int[] _seen;
        private int _generation;

        private AfterGrid(double cellSize, Entry[] entries)
        {
            _cellSize = cellSize;
            _entries = entries;
            _seen = new int[entries.Length];
        }

        public static AfterGrid Build(SyntheticBounds[] elements)
        {
            var entries = new Entry[elements.Length];
            for (var index = 0; index < elements.Length; index++)
                entries[index] = new Entry(index, elements[index]);

            var grid = new AfterGrid(ComputeCellSize(entries), entries);
            for (var index = 0; index < entries.Length; index++)
                grid.Insert(index, entries[index].Bounds);
            return grid;
        }

        public void Query(SyntheticBounds box, List<int> results)
        {
            results.Clear();
            _generation++;
            if (_generation == 0)
            {
                Array.Clear(_seen);
                _generation = 1;
            }

            if (!TryGetCellRange(box, out CellRange range))
            {
                foreach (Entry entry in _entries)
                    if (entry.Bounds.MayOverlap(box))
                        results.Add(entry.Id);
                return;
            }

            for (var x = range.MinX; x <= range.MaxX; x++)
            for (var y = range.MinY; y <= range.MaxY; y++)
            for (var z = range.MinZ; z <= range.MaxZ; z++)
            {
                if (!_cells.TryGetValue((x, y, z), out List<int>? candidates)) continue;

                foreach (int index in candidates)
                {
                    Entry entry = _entries[index];
                    if (!entry.Bounds.MayOverlap(box)) continue;
                    if (_seen[index] == _generation) continue;

                    _seen[index] = _generation;
                    results.Add(entry.Id);
                }
            }

            foreach (int index in _uncellable)
            {
                Entry entry = _entries[index];
                if (entry.Bounds.MayOverlap(box))
                    results.Add(entry.Id);
            }
        }

        private void Insert(int index, SyntheticBounds bounds)
        {
            if (!TryGetCellRange(bounds, out CellRange range))
            {
                _uncellable.Add(index);
                return;
            }

            for (var x = range.MinX; x <= range.MaxX; x++)
            for (var y = range.MinY; y <= range.MaxY; y++)
            for (var z = range.MinZ; z <= range.MaxZ; z++)
            {
                var cell = (x, y, z);
                if (!_cells.TryGetValue(cell, out List<int>? bucket))
                    _cells[cell] = bucket = [];
                bucket.Add(index);
            }
        }

        private bool TryGetCellRange(SyntheticBounds box, out CellRange range)
        {
            range = default;
            int minX = ToCell(box.MinX), maxX = ToCell(box.MaxX);
            int minY = ToCell(box.MinY), maxY = ToCell(box.MaxY);
            int minZ = ToCell(box.MinZ), maxZ = ToCell(box.MaxZ);
            if (maxX < minX || maxY < minY || maxZ < minZ) return false;

            long cellCount = (long)(maxX - minX + 1) * (maxY - minY + 1) * (maxZ - minZ + 1);
            if (cellCount is <= 0 or > MaxCellsPerEntry) return false;

            range = new CellRange(minX, maxX, minY, maxY, minZ, maxZ);
            return true;
        }

        private int ToCell(double value) => (int)Math.Floor(value / _cellSize);

        private static double ComputeCellSize(Entry[] entries)
        {
            List<double> extents = new(entries.Length);
            foreach (Entry entry in entries)
            {
                SyntheticBounds box = entry.Bounds;
                double extent = Math.Max(
                    box.MaxX - box.MinX,
                    Math.Max(box.MaxY - box.MinY, box.MaxZ - box.MinZ));
                if (extent > 1e-6) extents.Add(extent);
            }

            if (extents.Count == 0) return 1.0;
            extents.Sort();
            double median = extents[extents.Count / 2];
            return median > 1e-6 ? median : 1.0;
        }

        private readonly record struct Entry(int Id, SyntheticBounds Bounds);
    }
}
