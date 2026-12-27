using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Concurrent;
using System.Collections.Immutable;

namespace IDotUnderstand.Generator;

/// <summary>
/// Validates constant resource keys and resource base names used through the localization reader or generated accessors.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LocalizationKeyAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The diagnostic reported when a constant key does not exist in the resource set.</summary>
    public static readonly DiagnosticDescriptor UnknownKeyRule = new(
        "LOC001",
        "Unknown localization resource key",
        "The resource key '{0}' does not exist in '{1}'",
        "Localization",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>The diagnostic reported when a resource set does not exist.</summary>
    public static readonly DiagnosticDescriptor UnknownResourceRule = new(
        "LOC002",
        "Unknown localization resource set",
        "The resource set '{0}' does not exist",
        "Localization",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(UnknownKeyRule, UnknownResourceRule);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(compilationContext =>
        {
            if (!LocalizationOptions.TryFrom(
                    compilationContext.Options.AnalyzerConfigOptionsProvider,
                    out LocalizationOptions options))
                return;
            ImmutableDictionary<string, ImmutableHashSet<string>> resources = ReadResources(
                compilationContext.Options.AdditionalFiles,
                options,
                compilationContext.CancellationToken);
            if (resources.IsEmpty) return;

            ConcurrentDictionary<INamedTypeSymbol, ImmutableArray<string>> baseNameCache =
                new(SymbolEqualityComparer.Default);
            compilationContext.RegisterOperationAction(
                operationContext => AnalyzeInvocation(operationContext, resources, options, baseNameCache),
                OperationKind.Invocation);
        });
    }

    private static ImmutableDictionary<string, ImmutableHashSet<string>> ReadResources(
        ImmutableArray<AdditionalText> additionalFiles,
        LocalizationOptions options,
        CancellationToken cancellationToken)
    {
        ImmutableDictionary<string, ImmutableHashSet<string>>.Builder resources =
            ImmutableDictionary.CreateBuilder<string, ImmutableHashSet<string>>(StringComparer.Ordinal);
        foreach (AdditionalText file in additionalFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!ResourceNaming.TryGetBaseName(file.Path, options, out string baseName)) continue;

            SourceText? text = file.GetText(cancellationToken);
            if (text is null) continue;
            if (!ResourceFileParser.TryParse(text.ToString(), out ImmutableArray<RawResourceEntry> entries))
                continue;

            ImmutableHashSet<string>.Builder keys =
                ImmutableHashSet.CreateBuilder<string>(StringComparer.Ordinal);
            foreach (RawResourceEntry entry in entries)
                keys.Add(entry.Key);

            if (resources.TryGetValue(baseName, out ImmutableHashSet<string>? existing))
                resources[baseName] = existing.Union(keys);
            else
                resources[baseName] = keys.ToImmutable();
        }

        return resources.ToImmutable();
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        ImmutableDictionary<string, ImmutableHashSet<string>> resources,
        LocalizationOptions options,
        ConcurrentDictionary<INamedTypeSymbol, ImmutableArray<string>> baseNameCache)
    {
        IInvocationOperation invocation = (IInvocationOperation)context.Operation;
        IMethodSymbol method = invocation.TargetMethod;
        INamedTypeSymbol? containingType = method.ContainingType;
        if (containingType is null) return;

        if (containingType.Name == "LocalizationResourceReader"
            && string.Equals(containingType.ToDisplayString(), options.ReaderType, StringComparison.Ordinal))
        {
            AnalyzeReaderInvocation(context, invocation, method.Name, resources, options);
            return;
        }

        INamedTypeSymbol owner = containingType.Name == "Strings" && containingType.ContainingType is not null
            ? containingType.ContainingType
            : containingType;
        if (owner.ContainingType is not null) return;

        bool isLocalizedOwner = LocalizedTypeMetadata.TryGetResourceTypes(owner, options, out _);
        if (method.IsStatic
            && string.Equals(method.Name, "GetString", StringComparison.Ordinal)
            && (containingType.Name == "Strings" || isLocalizedOwner))
        {
            AnalyzeKey(context, invocation, 0, GetBaseNames(owner, options, baseNameCache), resources);
            return;
        }

        if (method.IsStatic
            && isLocalizedOwner
            && string.Equals(method.Name, "GetLocalizedString", StringComparison.Ordinal))
            AnalyzeKey(context, invocation, 0, GetBaseNames(owner, options, baseNameCache), resources);
    }

    private static ImmutableArray<string> GetBaseNames(
        INamedTypeSymbol owner,
        LocalizationOptions options,
        ConcurrentDictionary<INamedTypeSymbol, ImmutableArray<string>> baseNameCache) =>
        baseNameCache.GetOrAdd(owner, type => InferBaseNames(type, options));

    private static void AnalyzeReaderInvocation(
        OperationAnalysisContext context,
        IInvocationOperation invocation,
        string methodName,
        ImmutableDictionary<string, ImmutableHashSet<string>> resources,
        LocalizationOptions options)
    {
        if (string.Equals(methodName, "GetAllStrings", StringComparison.Ordinal))
        {
            AnalyzeResourceBase(context, invocation, 0, resources, options, out _);
            return;
        }

        if (!string.Equals(methodName, "GetString", StringComparison.Ordinal)
            && !string.Equals(methodName, "TryGetString", StringComparison.Ordinal))
            return;

        if (!AnalyzeResourceBase(context, invocation, 0, resources, options, out string baseName)) return;
        AnalyzeKey(context, invocation, 1, ImmutableArray.Create(baseName), resources);
    }

    private static bool AnalyzeResourceBase(
        OperationAnalysisContext context,
        IInvocationOperation invocation,
        int argumentIndex,
        ImmutableDictionary<string, ImmutableHashSet<string>> resources,
        LocalizationOptions options,
        out string baseName)
    {
        baseName = string.Empty;
        if (!TryGetConstantString(invocation, argumentIndex, out string constantBaseName)) return false;
        if (!constantBaseName.StartsWith(options.ResourcePrefix, StringComparison.Ordinal)) return false;

        if (!resources.ContainsKey(constantBaseName))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                UnknownResourceRule,
                GetArgumentLocation(invocation, argumentIndex),
                constantBaseName));
            return false;
        }

        baseName = constantBaseName;
        return true;
    }

    private static void AnalyzeKey(
        OperationAnalysisContext context,
        IInvocationOperation invocation,
        int argumentIndex,
        ImmutableArray<string> baseNames,
        ImmutableDictionary<string, ImmutableHashSet<string>> resources)
    {
        if (!TryGetConstantString(invocation, argumentIndex, out string key)) return;

        bool hasKnownBaseName = false;
        foreach (string baseName in baseNames)
        {
            if (!resources.TryGetValue(baseName, out ImmutableHashSet<string>? keys)) continue;
            hasKnownBaseName = true;
            if (keys.Contains(key)) return;
        }

        if (!hasKnownBaseName) return;

        System.Text.StringBuilder knownBaseNames = new();
        foreach (string baseName in baseNames)
        {
            if (!resources.ContainsKey(baseName)) continue;
            if (knownBaseNames.Length > 0) knownBaseNames.Append(", ");
            knownBaseNames.Append(baseName);
        }

        context.ReportDiagnostic(Diagnostic.Create(
            UnknownKeyRule,
            GetArgumentLocation(invocation, argumentIndex),
            key,
            knownBaseNames.ToString()));
    }

    private static ImmutableArray<string> InferBaseNames(INamedTypeSymbol owner, LocalizationOptions options)
    {
        ImmutableArray<string>.Builder names = ImmutableArray.CreateBuilder<string>();
        HashSet<string> seen = new(StringComparer.Ordinal);
        AddBaseName(owner);

        LocalizedTypeMetadata.TryGetResourceTypes(owner, options, out ImmutableArray<ITypeSymbol> resourceTypes);
        foreach (ITypeSymbol resourceType in resourceTypes)
        {
            if (resourceType is INamedTypeSymbol namedType)
                AddBaseName(namedType);
        }

        return names.ToImmutable();

        void AddBaseName(INamedTypeSymbol type)
        {
            string resourceBaseName = ResourceNaming.GetResourceBaseName(type);
            string lookupBaseName = ResourceNaming.ToLookupBaseName(resourceBaseName, options);
            if (seen.Add(lookupBaseName)) names.Add(lookupBaseName);
        }
    }

    private static bool TryGetConstantString(
        IInvocationOperation invocation,
        int argumentIndex,
        out string value)
    {
        value = string.Empty;
        if (!TryGetArgument(invocation, argumentIndex, out IArgumentOperation argument)) return false;
        if (!argument.Value.ConstantValue.HasValue) return false;
        if (argument.Value.ConstantValue.Value is not string constant) return false;

        value = constant;
        return true;
    }

    private static Location GetArgumentLocation(IInvocationOperation invocation, int argumentIndex)
    {
        if (TryGetArgument(invocation, argumentIndex, out IArgumentOperation argument))
            return argument.Syntax.GetLocation();
        return invocation.Syntax.GetLocation();
    }

    private static bool TryGetArgument(
        IInvocationOperation invocation,
        int parameterIndex,
        out IArgumentOperation argument)
    {
        foreach (IArgumentOperation candidate in invocation.Arguments)
        {
            if (candidate.Parameter?.Ordinal == parameterIndex)
            {
                argument = candidate;
                return true;
            }
        }

        argument = null!;
        return false;
    }
}
