using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.Serialization;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>Describes the local time-of-day window of a trigger as one or more intervals.</summary>
/// <remarks>
/// In YAML the value is either one mapping with <c>from</c>/<c>to</c> or a list of such mappings.
/// </remarks>
public sealed class TriggerWindowSettings : IYamlConvertible
{
    /// <summary>Gets or sets the configured intervals.</summary>
    public IReadOnlyList<TriggerWindowInterval> Intervals { get; set; } = [];

    void IYamlConvertible.Read(IParser parser, Type expectedType, ObjectDeserializer nestedObjectDeserializer)
    {
        List<TriggerWindowInterval> intervals = [];
        if (parser.Current is SequenceStart)
        {
            parser.MoveNext();
            while (parser.Current is not SequenceEnd)
                intervals.Add(ReadInterval(parser));
            parser.MoveNext();
        }
        else if (parser.Current is MappingStart)
        {
            intervals.Add(ReadInterval(parser));
        }

        Intervals = intervals;
    }

    void IYamlConvertible.Write(IEmitter emitter, ObjectSerializer nestedObjectSerializer) =>
        throw new NotSupportedException("Trigger configuration is read only.");

    private static TriggerWindowInterval ReadInterval(IParser parser)
    {
        parser.Consume<MappingStart>();
        string? from = null;
        string? to = null;
        while (parser.Current is not MappingEnd)
        {
            Scalar key = parser.Consume<Scalar>();
            Scalar value = parser.Consume<Scalar>();
            if (string.Equals(key.Value, "from", StringComparison.OrdinalIgnoreCase)) from = value.Value;
            else if (string.Equals(key.Value, "to", StringComparison.OrdinalIgnoreCase)) to = value.Value;
        }

        parser.MoveNext();
        return new TriggerWindowInterval { From = from, To = to };
    }
}
