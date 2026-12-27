using System.Collections.Immutable;
using System.Xml;
using System.Xml.Linq;

namespace IDotUnderstand.Generator;

internal readonly record struct RawResourceEntry(string Key, string Value);

internal static class ResourceFileParser
{
    public static bool TryParse(string content, out ImmutableArray<RawResourceEntry> entries)
    {
        ImmutableArray<RawResourceEntry>.Builder builder = ImmutableArray.CreateBuilder<RawResourceEntry>();
        try
        {
            XDocument document = XDocument.Parse(content);
            if (document.Root is not null)
            {
                foreach (XElement element in document.Root.Elements("data"))
                {
                    string? key = element.Attribute("name")?.Value;
                    if (string.IsNullOrWhiteSpace(key)) continue;

                    string value = element.Element("value")?.Value ?? string.Empty;
                    builder.Add(new RawResourceEntry(key!, value));
                }
            }
        }
        catch (XmlException)
        {
            entries = ImmutableArray<RawResourceEntry>.Empty;
            return false;
        }

        entries = builder.ToImmutable();
        return true;
    }
}
