namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

// The result of probing one parameter in one family type: the invalid regions and the map of every
// probed value, which is the diagnostic trace of the pair.
internal sealed record RegionSearch(IReadOnlyList<InvalidRegion> Regions, string Trace);

// Finds the invalid runs of one parameter in one family type with a gallop from the current value:
// the distance doubles until a value is rejected, the transition is bisected down to the reporting
// precision, and the search continues past the run. Probes are cached, so a value is never tested
// twice in the same pair.
internal sealed class BoundarySearch
{
    // Keeps a pathological family from probing forever. A typical pair needs well under a hundred
    // probes, and an unfinished search says so in the log instead of pretending the domain is clean.
    private const int ProbeBudgetPerPair = 256;

    // The first probe of a gallop steps one hundredth of the distance from zero: a boundary next to
    // the current value is found within a few probes, and a distant one takes about ten.
    private const int FirstOffsetDivisor = 100;

    // Two whole numbers less than one step apart are the same value, because the domain holds
    // nothing between them.
    private const double WholeNumberPointTolerance = 0.5;

    private readonly TypeProbeSession _session;
    private readonly FamilyParameter _parameter;
    private readonly ProbeDomain _domain;
    private readonly CancellationToken _cancellationToken;
    private readonly SortedDictionary<double, Sample> _samples = [];
    private double _firstOffset;

    public BoundarySearch(
        TypeProbeSession session,
        FamilyParameter parameter,
        ProbeDomain domain,
        CancellationToken cancellationToken)
    {
        _session = session;
        _parameter = parameter;
        _domain = domain;
        _cancellationToken = cancellationToken;
    }

    public int Probes { get; private set; }

    public int PreprocessorCalls { get; private set; }

    public bool Unsupported { get; private set; }

    public bool Incomplete { get; private set; }

    private bool CanContinue => !Unsupported && !Incomplete;

    public RegionSearch Run(double anchor)
    {
        // A value Revit cannot read as a number falls back to zero, which keeps the gallop finite.
        double start = double.IsNaN(anchor) || double.IsInfinity(anchor) ? 0 : _domain.Normalize(anchor);
        _firstOffset = Math.Max(_domain.Step, Math.Abs(start) / FirstOffsetDivisor);
        Sample current = Probe(start);
        List<InvalidRegion> regions = [];
        if (Unsupported) return Finish(regions);

        if (current.Broke)
        {
            // The current value itself fails, so the run around it is found from both sides.
            double? low = FindExit(start, Direction.Backward, out double? validBelow);
            double? high = FindExit(start, Direction.Forward, out double? validAbove);
            if (CanContinue)
                AddRegion(regions, low, high, start, current.Message);
            if (validBelow is { } below) Scan(Direction.Backward, below, regions);
            if (validAbove is { } above) Scan(Direction.Forward, above, regions);
        }
        else
        {
            Scan(Direction.Forward, start, regions);
            Scan(Direction.Backward, start, regions);
        }

        return Finish(regions);
    }

    // Walks away from a valid value and collects every invalid run it meets in one direction.
    private void Scan(Direction direction, double valid, List<InvalidRegion> regions)
    {
        while (CanContinue)
        {
            double? entry = FindEntry(valid, direction, out double broken);
            if (!CanContinue) return;
            if (entry is not { } entryValue) return;

            Sample brokenSample = _samples[broken];
            double? exit = FindExit(broken, direction, out double? beyond);
            if (!CanContinue) return;

            AddRegion(
                regions,
                direction == Direction.Forward ? entryValue : exit,
                direction == Direction.Forward ? exit : entryValue,
                broken,
                brokenSample.Message);

            if (beyond is not { } beyondValue) return;
            if (direction == Direction.Forward ? beyondValue <= valid : beyondValue >= valid) return;
            valid = beyondValue;
        }
    }

    // Moves from a valid value in one direction and returns the boundary of the run it enters,
    // or null when the domain ends without a rejected value.
    private double? FindEntry(double valid, Direction direction, out double broken)
    {
        broken = valid;
        if (!CanContinue) return null;

        double offset = _firstOffset;
        double current = valid;
        while (CanContinue)
        {
            if (IsBeyond(current, direction)) return null;

            double candidate = _domain.Normalize(current + Signed(offset, direction));

            Sample sample = Probe(candidate);
            if (!CanContinue) return null;
            if (!sample.Broke)
            {
                current = candidate;
                offset *= 2;
                continue;
            }

            broken = candidate;
            return Bisect(current, candidate);
        }

        return null;
    }

    // Moves from a rejected value in one direction and returns the boundary where the run ends,
    // or the tested edge when the run reaches it, so a reported range never extends past the
    // values the check really probed.
    private double? FindExit(double broken, Direction direction, out double? validBeyond)
    {
        validBeyond = null;
        if (!CanContinue) return null;

        double offset = _firstOffset;
        double current = broken;
        while (CanContinue)
        {
            if (IsBeyond(current, direction)) return direction == Direction.Forward ? _domain.Cap : _domain.Floor;

            double candidate = _domain.Normalize(current + Signed(offset, direction));

            Sample sample = Probe(candidate);
            if (!CanContinue) return null;
            if (sample.Broke)
            {
                current = candidate;
                offset *= 2;
                continue;
            }

            validBeyond = candidate;
            return Bisect(candidate, current);
        }

        return null;
    }

    // Narrows the transition between a valid and an invalid value and returns the invalid end:
    // the report never claims a value works when the probe rejected it. A whole-number domain
    // stops one step apart, and a middle that would repeat an end ends the search.
    private double Bisect(double valid, double invalid)
    {
        while (Math.Abs(invalid - valid) > _domain.Precision && CanContinue)
        {
            double middle = _domain.Normalize((valid + invalid) / 2);
            if (middle <= Math.Min(valid, invalid) || middle >= Math.Max(valid, invalid)) break;

            Sample sample = Probe(middle);
            if (!CanContinue) break;
            if (sample.Broke)
                invalid = middle;
            else
                valid = middle;
        }

        return invalid;
    }

    private void AddRegion(
        List<InvalidRegion> regions, double? low, double? high, double pointValue, string message)
    {
        bool isPoint = low is { } lowValue && high is { } highValue && IsSingleValue(lowValue, highValue);
        if (isPoint && _domain.SuppressZeroPoint && InvalidRegion.IsZeroPoint(pointValue)) return;
        regions.Add(isPoint
            ? new InvalidRegion.Point(pointValue, message)
            : new InvalidRegion.Range(low, high, message));
    }

    private bool IsSingleValue(double low, double high) => _domain.IsWholeNumbers
        ? Math.Abs(high - low) < WholeNumberPointTolerance
        : Math.Abs(high - low) <= _domain.Precision * 2;

    private Sample Probe(double value)
    {
        _cancellationToken.ThrowIfCancellationRequested();
        double normalized = _domain.Normalize(value);
        if (_samples.TryGetValue(normalized, out Sample cached)) return cached;

        ProbeOutcome outcome = _session.Probe(_parameter, normalized, _domain.IsWholeNumbers);
        Probes++;
        PreprocessorCalls += outcome.PreprocessorCalls;
        if (outcome.Unsupported)
        {
            Unsupported = true;
            return new(false, string.Empty);
        }

        Sample sample = new(outcome.Broke, outcome.Message);
        _samples[normalized] = sample;
        if (Probes >= ProbeBudgetPerPair) Incomplete = true;
        return sample;
    }

    // A direction reads as one word at the call site: a signed offset and an edge test depend on it.
    private bool IsBeyond(double value, Direction direction) => direction == Direction.Forward
        ? value >= _domain.Cap
        : value <= _domain.Floor;

    private static double Signed(double offset, Direction direction) =>
        direction == Direction.Forward ? offset : -offset;

    private RegionSearch Finish(List<InvalidRegion> regions)
    {
        // A '!' marks a value the probe rejected; the map is the diagnostic trace of this pair.
        string trace = string.Join(
            ",", _samples.Select(pair => _domain.Format(pair.Key) + (pair.Value.Broke ? "!" : string.Empty)));
        return new(regions, trace);
    }

    private enum Direction
    {
        Forward,
        Backward,
    }

    private readonly record struct Sample(bool Broke, string Message);
}
