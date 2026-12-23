using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Revit.Linter.Localization.Generator;

/// <summary>
/// Generates strongly typed localization members for annotated types from neutral resource files.
/// </summary>
[Generator]
public sealed class LocalizationPropertiesGenerator : IIncrementalGenerator
{
    private const string AttributeName = "Revit.Linter.Localization.GenerateLocalizedPropertiesAttribute";
    private const string LocalizationReader = "global::Revit.Linter.Localization.LocalizationResourceReader";
    private const string CurrentCulture = "global::System.Globalization.CultureInfo.CurrentCulture";

    private static readonly Regex IndexedPlaceholderRegex = new(
        @"(?<!\{)\{(\d+)(?:[^}]*)\}(?!\})",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// Registers the attribute source and incremental localization generation pipeline.
    /// </summary>
    /// <param name="context">The Roslyn incremental generator initialization context.</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<TargetType> targetTypes = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                AttributeName,
                static (node, _) => node is ClassDeclarationSyntax,
                static (syntaxContext, _) => CreateTargetType(syntaxContext));

        IncrementalValueProvider<ImmutableArray<ResourceFile>> resources = context.AdditionalTextsProvider
            .Where(static file => ResourceNaming.IsNeutralResource(file.Path))
            .Select(static (file, cancellationToken) => ReadResource(file, cancellationToken))
            .Where(static resource => resource is not null)
            .Select(static (resource, _) => resource!)
            .Collect();

        context.RegisterSourceOutput(targetTypes.Combine(resources), static (output, value) =>
        {
            TargetType targetType = value.Left;
            ImmutableArray<ResourceFile> matchedResources = FindResources(value.Right, targetType);
            if (matchedResources.IsDefaultOrEmpty) return;

            string hintName = $"{targetType.Symbol.ContainingNamespace.ToDisplayString()}."
                + $"{targetType.Symbol.Name}.Localization.g.cs";
            output.AddSource(hintName.Replace('.', '_'),
                SourceText.From(GenerateSource(targetType.Symbol, matchedResources), Encoding.UTF8));
        });
    }

    private static TargetType CreateTargetType(GeneratorAttributeSyntaxContext syntaxContext)
    {
        INamedTypeSymbol type = (INamedTypeSymbol)syntaxContext.TargetSymbol;
        ImmutableArray<ITypeSymbol>.Builder resourceTypes =
            ImmutableArray.CreateBuilder<ITypeSymbol>();
        foreach (AttributeData attribute in type.GetAttributes())
        {
            if (!string.Equals(
                    attribute.AttributeClass?.ToDisplayString(),
                    AttributeName,
                    StringComparison.Ordinal))
                continue;

            foreach (TypedConstant argument in attribute.ConstructorArguments)
            {
                if (argument.Kind == TypedConstantKind.Array)
                {
                    foreach (TypedConstant item in argument.Values)
                    {
                        if (item.Value is ITypeSymbol resourceType)
                            resourceTypes.Add(resourceType);
                    }
                }
                else if (argument.Value is ITypeSymbol resourceType)
                {
                    resourceTypes.Add(resourceType);
                }
            }
        }

        return new TargetType(type, resourceTypes.ToImmutable());
    }

    private static ImmutableArray<ResourceFile> FindResources(
        ImmutableArray<ResourceFile> resources,
        TargetType targetType)
    {
        ImmutableArray<ResourceFile>.Builder matched = ImmutableArray.CreateBuilder<ResourceFile>();
        HashSet<string> added = new(StringComparer.Ordinal);

        AddMatchingResource(resources, GetLookupBaseName(targetType.Symbol), matched, added);
        foreach (ITypeSymbol resourceType in targetType.ResourceTypes)
            AddMatchingResource(resources, GetLookupBaseName(resourceType), matched, added);

        return matched.ToImmutable();
    }

    private static void AddMatchingResource(
        ImmutableArray<ResourceFile> resources,
        string expectedBaseName,
        ImmutableArray<ResourceFile>.Builder matched,
        HashSet<string> added)
    {
        if (!added.Add(expectedBaseName)) return;

        ResourceFile? resource = resources.FirstOrDefault(item =>
            string.Equals(item.BaseName, expectedBaseName, StringComparison.Ordinal));
        if (resource is not null) matched.Add(resource);
    }

    private static string GetLookupBaseName(ITypeSymbol type)
    {
        string resourceBaseName = $"{type.ContainingNamespace.ToDisplayString()}.{type.Name}";
        return ResourceNaming.ToLookupBaseName(resourceBaseName);
    }

    private static ResourceFile? ReadResource(AdditionalText file, CancellationToken cancellationToken)
    {
        if (!ResourceNaming.TryGetBaseName(file.Path, out string baseName)) return null;

        SourceText? text = file.GetText(cancellationToken);
        if (text is null) return null;

        XDocument document = XDocument.Parse(text.ToString());
        ImmutableArray<ResourceEntry>.Builder entries = ImmutableArray.CreateBuilder<ResourceEntry>();
        if (document.Root is not null)
        {
            foreach (XElement element in document.Root.Elements("data"))
            {
                string? key = element.Attribute("name")?.Value;
                if (string.IsNullOrWhiteSpace(key)) continue;

                string value = element.Element("value")?.Value ?? string.Empty;
                entries.Add(new ResourceEntry(key!, ToPropertyName(key!), GetArgumentCount(value)));
            }
        }

        return new ResourceFile(baseName, entries.ToImmutable());
    }

    private static int GetArgumentCount(string value)
    {
        int highestIndex = -1;
        foreach (Match match in IndexedPlaceholderRegex.Matches(value))
        {
            if (int.TryParse(match.Groups[1].Value, out int index) && index > highestIndex)
                highestIndex = index;
        }

        return highestIndex + 1;
    }

    private static string GenerateSource(INamedTypeSymbol type, ImmutableArray<ResourceFile> resources)
    {
        string namespaceName = type.ContainingNamespace.ToDisplayString();
        ImmutableArray<MergedEntry> entries = MergeEntries(resources);
        string typeDeclaration = BuildTypeDeclaration(type);

        StringBuilder source = new();
        source.AppendLine("// <auto-generated />")
            .AppendLine("#nullable enable")
            .Append("namespace ").Append(namespaceName).AppendLine(";")
            .AppendLine();

        if (type.IsStatic)
            AppendStaticAccessor(source, typeDeclaration, resources, entries, isNested: false);
        else
            AppendInstanceType(source, typeDeclaration, resources, entries);

        return source.ToString();
    }

    private static ImmutableArray<MergedEntry> MergeEntries(ImmutableArray<ResourceFile> resources)
    {
        ImmutableArray<MergedEntry>.Builder entries = ImmutableArray.CreateBuilder<MergedEntry>();
        HashSet<string> keys = new(StringComparer.Ordinal);
        HashSet<string> propertyNames = new(StringComparer.Ordinal);
        foreach (ResourceFile resource in resources)
        {
            foreach (ResourceEntry entry in resource.Entries)
            {
                if (!keys.Add(entry.Key) || !propertyNames.Add(entry.PropertyName)) continue;
                entries.Add(new MergedEntry(resource.BaseName, entry.Key, entry.PropertyName, entry.ArgumentCount));
            }
        }

        return entries.ToImmutable();
    }

    private static void AppendInstanceType(
        StringBuilder source,
        string typeDeclaration,
        ImmutableArray<ResourceFile> resources,
        ImmutableArray<MergedEntry> entries)
    {
        source.Append("partial class ").AppendLine(typeDeclaration)
            .AppendLine("{")
            .AppendLine("    private static string GetLocalizedString(string key, params object?[] arguments) =>")
            .AppendLine("        Strings.GetString(key, arguments);")
            .AppendLine();

        foreach (string propertyName in entries.Select(entry => entry.PropertyName))
        {
            source.AppendLine("    /// <summary>Gets the localized text associated with this property.</summary>")
                .Append("    public string ").Append(propertyName)
                .Append(" => Strings.").Append(propertyName).AppendLine(";");
        }

        source.AppendLine();
        AppendStaticAccessor(source, "Strings", resources, entries, isNested: true, indent: "    ");
        source.AppendLine("}");
    }

    private static void AppendStaticAccessor(
        StringBuilder source,
        string typeDeclaration,
        ImmutableArray<ResourceFile> resources,
        ImmutableArray<MergedEntry> entries,
        bool isNested,
        string indent = "")
    {
        string memberIndent = indent + (isNested ? "    " : "");
        source.Append(indent);
        if (isNested)
        {
            source.Append("/// <summary>Provides static access to the localized texts of this type.</summary>")
                .AppendLine()
                .Append(indent)
                .Append("public static class ");
        }
        else
        {
            source.Append("static partial class ");
        }

        source.AppendLine(typeDeclaration)
            .Append(indent).AppendLine("{")
            .Append(memberIndent).Append("/// <summary>Gets the fully qualified resource base name of the primary resource.</summary>")
            .AppendLine()
            .Append(memberIndent).Append("public const string ResourceBaseName = \"")
            .Append(Escape(resources[0].BaseName)).AppendLine("\";")
            .AppendLine();
        AppendLookupMethods(source, resources, memberIndent);

        foreach (MergedEntry entry in entries)
        {
            source.AppendLine()
                .Append(memberIndent).AppendLine("/// <summary>Gets the localized text associated with this property.</summary>")
                .Append(memberIndent).Append("public static string ").Append(entry.PropertyName)
                .Append(" => ").Append(LocalizationReader)
                .Append(".GetString(\"").Append(Escape(entry.BaseName)).Append("\", \"")
                .Append(Escape(entry.Key)).AppendLine("\");");

            if (entry.ArgumentCount > 0)
            {
                source.AppendLine()
                    .Append(memberIndent).AppendLine("/// <summary>Gets the localized text with its format arguments substituted.</summary>")
                    .Append(memberIndent).Append("public static string Format").Append(entry.PropertyName).Append("(");
                for (int index = 0; index < entry.ArgumentCount; index++)
                {
                    if (index > 0) source.Append(", ");
                    source.Append("object? argument").Append(index);
                }

                if (entry.ArgumentCount <= 3)
                {
                    source.Append(") => string.Format(").Append(CurrentCulture).Append(", ")
                        .Append(LocalizationReader).Append(".GetString(\"")
                        .Append(Escape(entry.BaseName)).Append("\", \"")
                        .Append(Escape(entry.Key)).Append("\")");
                    for (int index = 0; index < entry.ArgumentCount; index++)
                        source.Append(", argument").Append(index);
                    source.AppendLine(");");
                }
                else
                {
                    source.Append(") => GetString(\"").Append(Escape(entry.Key)).Append("\"");
                    for (int index = 0; index < entry.ArgumentCount; index++)
                        source.Append(", argument").Append(index);
                    source.AppendLine(");");
                }
            }
        }

        source.Append(indent).AppendLine("}");
    }

    private static void AppendLookupMethods(
        StringBuilder source,
        ImmutableArray<ResourceFile> resources,
        string indent)
    {
        source.Append(indent).Append("/// <summary>Gets a localized text by its key.</summary>").AppendLine()
            .Append(indent).Append("public static string GetString(string key) => GetLocalizedText(key);")
            .AppendLine()
            .AppendLine()
            .Append(indent).Append("/// <summary>Gets a localized text and substitutes its format arguments.</summary>").AppendLine()
            .Append(indent).Append("public static string GetString(string key, params object?[] arguments)")
            .AppendLine()
            .Append(indent).AppendLine("{")
            .Append(indent).AppendLine("    string value = GetLocalizedText(key);")
            .Append(indent).AppendLine("    return arguments.Length == 0")
            .Append(indent).AppendLine("        ? value")
            .Append(indent).Append("        : string.Format(").Append(CurrentCulture).AppendLine(", value, arguments);")
            .Append(indent).AppendLine("}")
            .AppendLine()
            .Append(indent).Append("private static string GetLocalizedText(string key)").AppendLine()
            .Append(indent).AppendLine("{")
            .Append(indent).AppendLine("    string value;");

        foreach (ResourceFile resource in resources)
        {
            source.Append(indent).Append("    if (").Append(LocalizationReader)
                .Append(".TryGetString(\"").Append(Escape(resource.BaseName))
                .AppendLine("\", key, out value)) return value;");
        }

        source.Append(indent).AppendLine("    return key;")
            .Append(indent).AppendLine("}");
    }

    private static string BuildTypeDeclaration(INamedTypeSymbol type)
    {
        StringBuilder declaration = new(type.Name);
        if (type.TypeParameters.Length == 0) return declaration.ToString();

        declaration.Append('<');
        for (int index = 0; index < type.TypeParameters.Length; index++)
        {
            if (index > 0) declaration.Append(", ");
            declaration.Append(type.TypeParameters[index].Name);
        }

        declaration.Append('>');
        foreach (ITypeParameterSymbol parameter in type.TypeParameters)
        {
            List<string> constraints = [];
            if (parameter.HasUnmanagedTypeConstraint)
            {
                constraints.Add("unmanaged");
            }
            else if (parameter.HasValueTypeConstraint)
            {
                constraints.Add("struct");
            }
            else if (parameter.HasReferenceTypeConstraint)
            {
                constraints.Add(parameter.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated
                    ? "class?"
                    : "class");
            }
            else if (parameter.HasNotNullConstraint)
            {
                constraints.Add("notnull");
            }

            foreach (ITypeSymbol constraintType in parameter.ConstraintTypes)
                constraints.Add(constraintType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));

            if (parameter.HasConstructorConstraint && !parameter.HasValueTypeConstraint)
                constraints.Add("new()");

            if (constraints.Count > 0)
                declaration.Append(" where ").Append(parameter.Name).Append(" : ").Append(string.Join(", ", constraints));
        }

        return declaration.ToString();
    }

    private static string ToPropertyName(string key)
    {
        StringBuilder result = new();
        bool upper = true;
        foreach (char character in key)
        {
            if (!char.IsLetterOrDigit(character))
            {
                upper = true;
                continue;
            }

            result.Append(upper ? char.ToUpperInvariant(character) : character);
            upper = false;
        }
        return result.ToString();
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private sealed record TargetType(INamedTypeSymbol Symbol, ImmutableArray<ITypeSymbol> ResourceTypes);

    private sealed record ResourceFile(string BaseName, ImmutableArray<ResourceEntry> Entries);

    private sealed record ResourceEntry(string Key, string PropertyName, int ArgumentCount);

    private sealed record MergedEntry(string BaseName, string Key, string PropertyName, int ArgumentCount);
}
