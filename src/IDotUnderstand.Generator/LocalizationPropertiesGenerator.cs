using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Text;

namespace IDotUnderstand.Generator;

/// <summary>
/// Generates strongly typed localization members for annotated types from neutral resource files.
/// </summary>
[Generator]
public sealed class LocalizationPropertiesGenerator : IIncrementalGenerator
{
    private const string CurrentCulture = "global::System.Globalization.CultureInfo.CurrentCulture";

    /// <summary>The diagnostic reported when a resource key cannot be turned into a valid C# property name.</summary>
    public static readonly DiagnosticDescriptor InvalidResourceKeyRule = new(
        "LOC003",
        "Invalid localization resource key",
        "The resource key '{0}' in '{1}' does not produce a valid C# property name",
        "Localization",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>The diagnostic reported when two resource keys produce the same property name.</summary>
    public static readonly DiagnosticDescriptor DuplicatePropertyNameRule = new(
        "LOC004",
        "Duplicate localization property name",
        "The resource key '{0}' in '{1}' produces the property name '{2}', which is already used by key '{3}'",
        "Localization",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>The diagnostic reported when the annotated type shape is not supported by the generator.</summary>
    public static readonly DiagnosticDescriptor UnsupportedTypeRule = new(
        "LOC005",
        "Unsupported localization type",
        "The localized type '{0}' must be a top-level non-record class",
        "Localization",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>The diagnostic reported when a generated property would collide with another member.</summary>
    public static readonly DiagnosticDescriptor SkippedPropertyRule = new(
        "LOC006",
        "Localization property skipped",
        "The resource key '{0}' in '{1}' is skipped because the generated property name '{2}' collides with an existing member, a generated member or a referenced type name",
        "Localization",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>
    /// Registers the attribute source and incremental localization generation pipeline.
    /// </summary>
    /// <param name="context">The Roslyn incremental generator initialization context.</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValueProvider<LocalizationOptions?> options = context.AnalyzerConfigOptionsProvider
            .Select(static (provider, _) =>
                LocalizationOptions.TryFrom(provider, out LocalizationOptions parsed) ? parsed : null);

        IncrementalValuesProvider<INamedTypeSymbol> symbols = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is TypeDeclarationSyntax declaration && HasCandidateAttribute(declaration),
                static (syntaxContext, cancellationToken) =>
                {
                    if (syntaxContext.SemanticModel.GetDeclaredSymbol(syntaxContext.Node, cancellationToken) is not INamedTypeSymbol symbol)
                        return null;
                    return IsEarlierAttributedDeclaration(symbol, syntaxContext.Node, cancellationToken) ? null : symbol;
                })
            .Where(static symbol => symbol is not null)
            .Select(static (symbol, _) => symbol!)
            .WithComparer(SymbolEqualityComparer.Default);

        IncrementalValueProvider<ImmutableArray<ResourceFile>> resources = context.AdditionalTextsProvider
            .Where(static file => ResourceNaming.IsNeutralResource(file.Path))
            .Combine(options)
            .Select(static (pair, cancellationToken) => pair.Right is null
                ? null
                : ReadResource(pair.Left, pair.Right, cancellationToken))
            .Where(static resource => resource is not null)
            .Select(static (resource, _) => resource!)
            .Collect();
        IncrementalValuesProvider<LocalizationTarget> targets = symbols
            .Combine(options)
            .Combine(context.CompilationProvider)
            .Select(static (pair, _) =>
            {
                (INamedTypeSymbol symbol, LocalizationOptions? parsedOptions) = pair.Left;
                return parsedOptions is null
                    ? null
                    : CreateLocalizationTarget(symbol, parsedOptions, pair.Right);
            })
            .Where(static target => target is not null)
            .Select(static (target, _) => target!);

        IncrementalValueProvider<ImmutableDictionary<string, ResourceFile>> resourcesByBaseName = resources
            .Select(static (items, _) => BuildResourceMap(items));

        context.RegisterSourceOutput(targets.Combine(resourcesByBaseName), static (output, value) =>
        {
            (LocalizationTarget target, ImmutableDictionary<string, ResourceFile> resources) = value;
            if (target.IsUnsupported)
            {
                output.ReportDiagnostic(Diagnostic.Create(
                    UnsupportedTypeRule,
                    Location.None,
                    target.DisplayName));
                return;
            }

            ImmutableArray<ResourceFile> matchedResources = FindResources(resources, target.BaseNames);
            if (matchedResources.IsDefaultOrEmpty) return;

            output.AddSource(target.HintName,
                SourceText.From(GenerateSource(target, matchedResources, output), Encoding.UTF8));
        });
    }

    private static LocalizationTarget? CreateLocalizationTarget(
        INamedTypeSymbol symbol,
        LocalizationOptions options,
        Compilation compilation)
    {
        if (symbol.ContainingType is not null || symbol.IsRecord || symbol.TypeKind != TypeKind.Class)
        {
            return new LocalizationTarget(
                HintName: string.Empty,
                NamespaceName: string.Empty,
                TypeHeader: string.Empty,
                ReaderType: string.Empty,
                IsStatic: false,
                IsUnsupported: true,
                HasGeneratedBase: false,
                DisplayName: symbol.ToDisplayString(),
                BaseNames: default,
                SkipNames: default,
                InheritedNames: default);
        }

        if (!LocalizedTypeMetadata.TryGetResourceTypes(symbol, options, out ImmutableArray<ITypeSymbol> resourceTypes))
            return null;

        ImmutableArray<string>.Builder baseNames = ImmutableArray.CreateBuilder<string>();
        baseNames.Add(GetLookupBaseName(symbol, options));
        foreach (ITypeSymbol resourceType in resourceTypes)
            baseNames.Add(GetLookupBaseName(resourceType, options));

        (ImmutableArray<string> skipNames, ImmutableArray<string> inheritedNames, bool hasGeneratedBase) =
            CollectMemberNames(symbol, options, compilation);

        string namespacePrefix = symbol.ContainingNamespace.IsGlobalNamespace
            ? string.Empty
            : symbol.ContainingNamespace.ToDisplayString() + ".";
        string hintName = $"{namespacePrefix}{symbol.Name}.Localization.g.cs";
        return new LocalizationTarget(
            HintName: hintName.Replace('.', '_'),
            NamespaceName: symbol.ContainingNamespace.IsGlobalNamespace
                ? string.Empty
                : symbol.ContainingNamespace.ToDisplayString(),
            TypeHeader: BuildTypeHeader(symbol),
            ReaderType: options.ReaderType,
            IsStatic: symbol.IsStatic,
            IsUnsupported: false,
            HasGeneratedBase: hasGeneratedBase,
            DisplayName: string.Empty,
            BaseNames: new EquatableArray<string>(baseNames.ToImmutable()),
            SkipNames: new EquatableArray<string>(skipNames),
            InheritedNames: new EquatableArray<string>(inheritedNames));
    }

    private static (ImmutableArray<string> SkipNames, ImmutableArray<string> InheritedNames, bool HasGeneratedBase)
        CollectMemberNames(INamedTypeSymbol symbol, LocalizationOptions options, Compilation compilation)
    {
        HashSet<string> skipNames = new(StringComparer.Ordinal);
        HashSet<string> inheritedNames = new(StringComparer.Ordinal);
        bool hasGeneratedBase = false;

        for (INamedTypeSymbol? current = symbol.BaseType; current is not null; current = current.BaseType)
        {
            if (HasGenerationAttribute(current, options))
                hasGeneratedBase = true;
        }

        for (INamedTypeSymbol? current = symbol; current is not null; current = current.BaseType)
        {
            bool isOwn = SymbolEqualityComparer.Default.Equals(current, symbol);
            foreach (ISymbol member in current.GetMembers())
            {
                if (member.IsImplicitlyDeclared) continue;
                if (isOwn)
                {
                    skipNames.Add(member.Name);
                }
                else if (IsInheritedAccessible(member))
                {
                    inheritedNames.Add(member.Name);
                }

                if (member is IFieldSymbol field
                    && HasAttributeName(field, "ObservablePropertyAttribute")
                    && TryGetGeneratedPropertyName(field.Name, out string propertyName))
                {
                    skipNames.Add(propertyName);
                    inheritedNames.Remove(propertyName);
                }
                else if (member is IMethodSymbol method && HasAttributeName(method, "RelayCommandAttribute"))
                {
                    string commandName = method.Name + "Command";
                    skipNames.Add(commandName);
                    inheritedNames.Remove(commandName);
                }
            }
        }

        if (symbol.IsStatic)
        {
            skipNames.Add(symbol.Name);
            skipNames.Add("ResourceBaseName");
            skipNames.Add("GetString");
            skipNames.Add("GetLocalizedText");
        }
        else
        {
            skipNames.Add("Strings");
            skipNames.Add("GetLocalizedString");
        }

        foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
        {
            SyntaxNode node = reference.GetSyntax();
            if (compilation.GetSemanticModel(node.SyntaxTree) is not SemanticModel semanticModel) continue;
            foreach (SimpleNameSyntax nameSyntax in node.DescendantNodes().OfType<SimpleNameSyntax>())
            {
                if (semanticModel.GetSymbolInfo(nameSyntax).Symbol is ITypeSymbol typeSymbol)
                    skipNames.Add(typeSymbol.Name);
            }
        }

        foreach (string skipName in skipNames)
            inheritedNames.Remove(skipName);

        return (skipNames.ToImmutableArray(), inheritedNames.ToImmutableArray(), hasGeneratedBase);
    }

    private static bool HasGenerationAttribute(INamedTypeSymbol type, LocalizationOptions options) =>
        type.GetAttributes().Any(attribute =>
            attribute.AttributeClass is { Name: "GenerateLocalizedPropertiesAttribute" } attributeClass
            && string.Equals(
                attributeClass.ContainingNamespace.IsGlobalNamespace
                    ? string.Empty
                    : attributeClass.ContainingNamespace.ToDisplayString(),
                options.RuntimeNamespace,
                StringComparison.Ordinal));

    private static bool IsInheritedAccessible(ISymbol member) =>
        member.DeclaredAccessibility is Accessibility.Public
            or Accessibility.Protected
            or Accessibility.ProtectedOrInternal;

    private static bool TryGetGeneratedPropertyName(string fieldName, out string propertyName)
    {
        propertyName = string.Empty;
        int prefixLength = 0;
        if (fieldName.StartsWith("_", StringComparison.Ordinal)) prefixLength = 1;
        else if (fieldName.StartsWith("m_", StringComparison.Ordinal)) prefixLength = 2;
        if (prefixLength == 0 || fieldName.Length <= prefixLength) return false;
        if (!char.IsLetter(fieldName[prefixLength])) return false;

        propertyName = char.ToUpperInvariant(fieldName[prefixLength]) + fieldName.Substring(prefixLength + 1);
        return true;
    }

    private static bool HasAttributeName(ISymbol symbol, string attributeName) =>
        symbol.GetAttributes().Any(attribute =>
            string.Equals(attribute.AttributeClass?.Name, attributeName, StringComparison.Ordinal));

    private static bool HasCandidateAttribute(TypeDeclarationSyntax declaration)
    {
        foreach (AttributeListSyntax list in declaration.AttributeLists)
        {
            foreach (AttributeSyntax attribute in list.Attributes)
            {
                string name = attribute.Name switch
                {
                    SimpleNameSyntax simple => simple.Identifier.ValueText,
                    QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
                    AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
                    _ => string.Empty,
                };
                if (string.Equals(name, "GenerateLocalizedProperties", StringComparison.Ordinal)
                    || string.Equals(name, "GenerateLocalizedPropertiesAttribute", StringComparison.Ordinal))
                    return true;
            }
        }

        return false;
    }

    private static bool IsEarlierAttributedDeclaration(
        INamedTypeSymbol symbol,
        SyntaxNode current,
        CancellationToken cancellationToken)
    {
        foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
        {
            SyntaxNode node = reference.GetSyntax(cancellationToken);
            if (node.SyntaxTree == current.SyntaxTree && node.Span == current.Span)
                return false;
            if (node is TypeDeclarationSyntax declaration && HasCandidateAttribute(declaration))
                return true;
        }

        return false;
    }

    private static ImmutableDictionary<string, ResourceFile> BuildResourceMap(ImmutableArray<ResourceFile> resources)
    {
        ImmutableDictionary<string, ResourceFile>.Builder builder =
            ImmutableDictionary.CreateBuilder<string, ResourceFile>(StringComparer.Ordinal);
        for (int index = resources.Length - 1; index >= 0; index--)
            builder[resources[index].BaseName] = resources[index];
        return builder.ToImmutable();
    }

    private static ImmutableArray<ResourceFile> FindResources(
        IReadOnlyDictionary<string, ResourceFile> resources,
        EquatableArray<string> baseNames)
    {
        ImmutableArray<ResourceFile>.Builder matched = ImmutableArray.CreateBuilder<ResourceFile>();
        HashSet<string> added = new(StringComparer.Ordinal);
        foreach (string baseName in baseNames)
        {
            if (!added.Add(baseName)) continue;
            if (resources.TryGetValue(baseName, out ResourceFile? resource))
                matched.Add(resource);
        }

        return matched.ToImmutable();
    }

    private static string GetLookupBaseName(ITypeSymbol type, LocalizationOptions options) =>
        ResourceNaming.ToLookupBaseName(ResourceNaming.GetResourceBaseName(type), options);

    private static ResourceFile? ReadResource(
        AdditionalText file,
        LocalizationOptions options,
        CancellationToken cancellationToken)
    {
        if (!ResourceNaming.TryGetBaseName(file.Path, options, out string baseName)) return null;

        SourceText? text = file.GetText(cancellationToken);
        if (text is null) return null;

        if (!ResourceFileParser.TryParse(text.ToString(), out ImmutableArray<RawResourceEntry> rawEntries))
            return null;

        ImmutableArray<ResourceEntry>.Builder entries = ImmutableArray.CreateBuilder<ResourceEntry>();
        foreach (RawResourceEntry rawEntry in rawEntries)
        {
            entries.Add(new ResourceEntry(
                rawEntry.Key,
                ToPropertyName(rawEntry.Key),
                GetArgumentCount(rawEntry.Value)));
        }

        return new ResourceFile(baseName, new EquatableArray<ResourceEntry>(entries.ToImmutable()));
    }

    private static int GetArgumentCount(string value)
    {
        int highestIndex = -1;
        int index = 0;
        while (index < value.Length)
        {
            char current = value[index];
            if (current == '{')
            {
                if (index + 1 < value.Length && value[index + 1] == '{')
                {
                    index += 2;
                    continue;
                }

                int digitStart = index + 1;
                int cursor = digitStart;
                int placeholderIndex = 0;
                bool overflow = false;
                while (cursor < value.Length && char.IsDigit(value[cursor]))
                {
                    int digit = value[cursor] - '0';
                    if (placeholderIndex > (int.MaxValue - digit) / 10)
                        overflow = true;
                    else if (!overflow)
                        placeholderIndex = (placeholderIndex * 10) + digit;
                    cursor++;
                }

                if (cursor > digitStart && !overflow)
                {
                    if (placeholderIndex > highestIndex) highestIndex = placeholderIndex;
                    int close = value.IndexOf('}', cursor);
                    if (close < 0) break;
                    index = close + 1;
                    continue;
                }
            }
            else if (current == '}' && index + 1 < value.Length && value[index + 1] == '}')
            {
                index += 2;
                continue;
            }

            index++;
        }

        return highestIndex + 1;
    }

    private static string GenerateSource(
        LocalizationTarget target,
        ImmutableArray<ResourceFile> resources,
        SourceProductionContext output)
    {
        ImmutableArray<MergedEntry> entries = MergeEntries(resources, output);

        StringBuilder source = new();
        source.AppendLine("// <auto-generated />")
            .AppendLine("#nullable enable");
        if (target.HasGeneratedBase)
            source.AppendLine("#pragma warning disable CS0109");
        if (!string.IsNullOrEmpty(target.NamespaceName))
            source.Append("namespace ").Append(target.NamespaceName).AppendLine(";");
        source.AppendLine();

        if (target.IsStatic)
        {
            ImmutableArray<MergedEntry> staticEntries = FilterStaticEntries(entries, target.SkipNames, output);
            AppendTopLevelStaticAccessor(source, target.TypeHeader, resources, staticEntries, target.ReaderType);
        }
        else
            AppendInstanceType(source, target, resources, entries, output);

        return source.ToString();
    }

    private static ImmutableArray<MergedEntry> MergeEntries(
        ImmutableArray<ResourceFile> resources,
        SourceProductionContext output)
    {
        ImmutableArray<MergedEntry>.Builder entries = ImmutableArray.CreateBuilder<MergedEntry>();
        HashSet<string> keys = new(StringComparer.Ordinal);
        Dictionary<string, string> propertyNames = new(StringComparer.Ordinal);
        foreach (ResourceFile resource in resources)
        {
            foreach (ResourceEntry entry in resource.Entries)
            {
                if (!IsValidPropertyName(entry.PropertyName))
                {
                    output.ReportDiagnostic(Diagnostic.Create(
                        InvalidResourceKeyRule,
                        Location.None,
                        entry.Key,
                        resource.BaseName));
                    continue;
                }

                if (!keys.Add(entry.Key)) continue;
                if (propertyNames.TryGetValue(entry.PropertyName, out string? existingKey))
                {
                    output.ReportDiagnostic(Diagnostic.Create(
                        DuplicatePropertyNameRule,
                        Location.None,
                        entry.Key,
                        resource.BaseName,
                        entry.PropertyName,
                        existingKey));
                    continue;
                }

                propertyNames.Add(entry.PropertyName, entry.Key);
                entries.Add(new MergedEntry(resource.BaseName, entry.Key, entry.PropertyName, entry.ArgumentCount));
            }
        }

        return entries.ToImmutable();
    }

    private static bool IsValidPropertyName(string propertyName) =>
        propertyName.Length > 0 && !char.IsDigit(propertyName[0]);

    private static ImmutableArray<MergedEntry> FilterStaticEntries(
        ImmutableArray<MergedEntry> entries,
        EquatableArray<string> skipNames,
        SourceProductionContext output)
    {
        HashSet<string> usedNames = new(skipNames, StringComparer.Ordinal);
        ImmutableArray<MergedEntry>.Builder filtered = ImmutableArray.CreateBuilder<MergedEntry>();
        foreach (MergedEntry entry in entries)
        {
            if (usedNames.Add(entry.PropertyName))
            {
                filtered.Add(entry);
            }
            else
            {
                output.ReportDiagnostic(Diagnostic.Create(
                    SkippedPropertyRule,
                    Location.None,
                    entry.Key,
                    entry.BaseName,
                    entry.PropertyName));
            }
        }

        return filtered.ToImmutable();
    }

    private static void AppendInstanceType(
        StringBuilder source,
        LocalizationTarget target,
        ImmutableArray<ResourceFile> resources,
        ImmutableArray<MergedEntry> entries,
        SourceProductionContext output)
    {
        source.Append("partial class ").AppendLine(target.TypeHeader)
            .AppendLine("{")
            .AppendLine("    private static string GetLocalizedString(string key, params object?[] arguments) =>")
            .AppendLine("        Strings.GetString(key, arguments);")
            .AppendLine();

        HashSet<string> usedNames = new(target.SkipNames, StringComparer.Ordinal);
        HashSet<string> inheritedNames = new(target.InheritedNames, StringComparer.Ordinal);
        foreach (MergedEntry entry in entries)
        {
            string propertyName = entry.PropertyName;
            if (usedNames.Add(propertyName))
            {
                string hideModifier = inheritedNames.Contains(propertyName) || target.HasGeneratedBase
                    ? "new "
                    : string.Empty;
                source.AppendLine("    /// <summary>Gets the localized text associated with this property.</summary>")
                    .Append("    public ").Append(hideModifier).Append("string ").Append(propertyName)
                    .Append(" => Strings.").Append(propertyName).AppendLine(";");
            }
            else
            {
                output.ReportDiagnostic(Diagnostic.Create(
                    SkippedPropertyRule,
                    Location.None,
                    entry.Key,
                    entry.BaseName,
                    propertyName));
            }
        }

        string nestedHideModifier = target.HasGeneratedBase || inheritedNames.Contains("Strings")
            ? "new "
            : string.Empty;
        source.AppendLine()
            .AppendLine("    /// <summary>Provides static access to the localized texts of this type.</summary>")
            .Append("    public ").Append(nestedHideModifier).AppendLine("static class Strings");
        AppendAccessorBody(source, resources, entries, target.ReaderType, classIndent: "    ");
        source.AppendLine("}");
    }

    private static void AppendTopLevelStaticAccessor(
        StringBuilder source,
        string typeDeclaration,
        ImmutableArray<ResourceFile> resources,
        ImmutableArray<MergedEntry> entries,
        string readerType)
    {
        source.Append("static partial class ").AppendLine(typeDeclaration);
        AppendAccessorBody(source, resources, entries, readerType, classIndent: string.Empty);
    }

    private static void AppendAccessorBody(
        StringBuilder source,
        ImmutableArray<ResourceFile> resources,
        ImmutableArray<MergedEntry> entries,
        string readerType,
        string classIndent)
    {
        string memberIndent = classIndent + "    ";
        string localizationReader = "global::" + readerType;
        source.Append(classIndent).AppendLine("{")
            .Append(memberIndent).Append("/// <summary>Gets the fully qualified resource base name of the primary resource.</summary>")
            .AppendLine()
            .Append(memberIndent).Append("public const string ResourceBaseName = \"")
            .Append(Escape(resources[0].BaseName)).AppendLine("\";")
            .AppendLine();
        AppendLookupMethods(source, resources, memberIndent, localizationReader);
        AppendStaticProperties(source, entries, localizationReader, memberIndent);
        source.Append(classIndent).AppendLine("}");
    }

    private static void AppendStaticProperties(
        StringBuilder source,
        ImmutableArray<MergedEntry> entries,
        string localizationReader,
        string memberIndent)
    {
        foreach (MergedEntry entry in entries)
        {
            source.AppendLine()
                .Append(memberIndent).AppendLine("/// <summary>Gets the localized text associated with this property.</summary>")
                .Append(memberIndent).Append("public static string ").Append(entry.PropertyName)
                .Append(" => ").Append(localizationReader)
                .Append(".GetString(\"").Append(Escape(entry.BaseName)).Append("\", \"")
                .Append(Escape(entry.Key)).AppendLine("\");");

            if (entry.ArgumentCount > 0)
                AppendStaticFormatMethod(source, entry, localizationReader, memberIndent);
        }
    }

    private static void AppendStaticFormatMethod(
        StringBuilder source,
        MergedEntry entry,
        string localizationReader,
        string memberIndent)
    {
        source.AppendLine()
            .Append(memberIndent).AppendLine("/// <summary>Gets the localized text with its format arguments substituted.</summary>")
            .Append(memberIndent).Append("public static string Format").Append(entry.PropertyName).Append("(");
        for (int index = 0; index < entry.ArgumentCount; index++)
        {
            if (index > 0) source.Append(", ");
            source.Append("object? argument").Append(index);
        }

        source.Append(") => string.Format(").Append(CurrentCulture).Append(", ")
            .Append(localizationReader).Append(".GetString(\"")
            .Append(Escape(entry.BaseName)).Append("\", \"")
            .Append(Escape(entry.Key)).Append("\")");
        for (int index = 0; index < entry.ArgumentCount; index++)
            source.Append(", argument").Append(index);
        source.AppendLine(");");
    }

    private static void AppendLookupMethods(
        StringBuilder source,
        ImmutableArray<ResourceFile> resources,
        string methodIndent,
        string localizationReader)
    {
        source.Append(methodIndent).Append("/// <summary>Gets a localized text by its key.</summary>").AppendLine()
            .Append(methodIndent).Append("public static string GetString(string key) => GetLocalizedText(key);")
            .AppendLine()
            .AppendLine()
            .Append(methodIndent).Append("/// <summary>Gets a localized text and substitutes its format arguments.</summary>").AppendLine()
            .Append(methodIndent).Append("public static string GetString(string key, params object?[] arguments)")
            .AppendLine()
            .Append(methodIndent).AppendLine("{")
            .Append(methodIndent).AppendLine("    string value = GetLocalizedText(key);")
            .Append(methodIndent).AppendLine("    return arguments.Length == 0")
            .Append(methodIndent).AppendLine("        ? value")
            .Append(methodIndent).Append("        : string.Format(").Append(CurrentCulture).AppendLine(", value, arguments);")
            .Append(methodIndent).AppendLine("}")
            .AppendLine()
            .Append(methodIndent).Append("private static string GetLocalizedText(string key)").AppendLine()
            .Append(methodIndent).AppendLine("{")
            .Append(methodIndent).AppendLine("    string value;");

        foreach (ResourceFile resource in resources)
        {
            source.Append(methodIndent).Append("    if (").Append(localizationReader)
                .Append(".TryGetString(\"").Append(Escape(resource.BaseName))
                .AppendLine("\", key, out value)) return value;");
        }

        source.Append(methodIndent).AppendLine("    return key;")
            .Append(methodIndent).AppendLine("}");
    }

    private static string BuildTypeHeader(INamedTypeSymbol type)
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

    private static string Escape(string value)
    {
        StringBuilder? escaped = null;
        for (int index = 0; index < value.Length; index++)
        {
            string? replacement = value[index] switch
            {
                '\\' => "\\\\",
                '"' => "\\\"",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                '\0' => "\\0",
                _ => null,
            };

            if (replacement is null)
            {
                escaped?.Append(value[index]);
                continue;
            }

            escaped ??= new StringBuilder(value.Length + 8).Append(value, 0, index);
            escaped.Append(replacement);
        }

        return escaped?.ToString() ?? value;
    }

    private sealed record LocalizationTarget(
        string HintName,
        string NamespaceName,
        string TypeHeader,
        string ReaderType,
        bool IsStatic,
        bool IsUnsupported,
        bool HasGeneratedBase,
        string DisplayName,
        EquatableArray<string> BaseNames,
        EquatableArray<string> SkipNames,
        EquatableArray<string> InheritedNames);

    private sealed record ResourceFile(string BaseName, EquatableArray<ResourceEntry> Entries);

    private sealed record ResourceEntry(string Key, string PropertyName, int ArgumentCount);

    private sealed record MergedEntry(string BaseName, string Key, string PropertyName, int ArgumentCount);
}
