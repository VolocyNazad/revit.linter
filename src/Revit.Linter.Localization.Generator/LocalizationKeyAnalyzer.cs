using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Xml.Linq;

namespace Revit.Linter.Localization.Generator;

/// <summary>
/// Validates constant resource keys and resource base names used through the localization reader or generated accessors.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LocalizationKeyAnalyzer : DiagnosticAnalyzer
{
    private const string LocalizationReaderType = "Revit.Linter.Localization.LocalizationResourceReader";
    private const string LocalizationPrefix = "Revit.Linter.Localization.";
    private const string AttributeName = "Revit.Linter.Localization.GenerateLocalizedPropertiesAttribute";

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
            ImmutableDictionary<string, ImmutableHashSet<string>> resources = ReadResources(
                compilationContext.Options.AdditionalFiles);
            if (resources.IsEmpty) return;

            compilationContext.RegisterOperationAction(
                operationContext => AnalyzeInvocation(operationContext, resources),
                OperationKind.Invocation);
        });
    }

    private static ImmutableDictionary<string, ImmutableHashSet<string>> ReadResources(
        ImmutableArray<AdditionalText> additionalFiles)
    {
        ImmutableDictionary<string, ImmutableHashSet<string>>.Builder resources =
            ImmutableDictionary.CreateBuilder<string, ImmutableHashSet<string>>(StringComparer.Ordinal);
        foreach (AdditionalText file in additionalFiles)
        {
            if (!ResourceNaming.TryGetBaseName(file.Path, out string baseName)) continue;

            SourceText? text = file.GetText();
            if (text is null) continue;

            ImmutableHashSet<string>.Builder keys =
                ImmutableHashSet.CreateBuilder<string>(StringComparer.Ordinal);
            try
            {
                XDocument document = XDocument.Parse(text.ToString());
                if (document.Root is not null)
                {
                    foreach (XElement element in document.Root.Elements("data"))
                    {
                        string? key = element.Attribute("name")?.Value;
                        if (!string.IsNullOrWhiteSpace(key)) keys.Add(key!);
                    }
                }
            }
            catch (Exception)
            {
                continue;
            }

            resources[baseName] = keys.ToImmutable();
        }

        return resources.ToImmutable();
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        ImmutableDictionary<string, ImmutableHashSet<string>> resources)
    {
        IInvocationOperation invocation = (IInvocationOperation)context.Operation;
        IMethodSymbol method = invocation.TargetMethod;
        INamedTypeSymbol? containingType = method.ContainingType;
        if (containingType is null) return;

        string containingTypeName = containingType.ToDisplayString();
        if (string.Equals(containingTypeName, LocalizationReaderType, StringComparison.Ordinal))
        {
            AnalyzeReaderInvocation(context, invocation, method.Name, resources);
            return;
        }

        INamedTypeSymbol owner = containingType.Name == "Strings" && containingType.ContainingType is not null
            ? containingType.ContainingType
            : containingType;
        if (owner.ContainingType is not null) return;

        if (method.IsStatic
            && string.Equals(method.Name, "GetString", StringComparison.Ordinal)
            && (containingType.Name == "Strings" || owner.Name.EndsWith("Localizations", StringComparison.Ordinal)))
        {
            AnalyzeKey(context, invocation, 0, InferBaseNames(owner), resources);
            return;
        }

        if (method.IsStatic && string.Equals(method.Name, "GetLocalizedString", StringComparison.Ordinal))
            AnalyzeKey(context, invocation, 0, InferBaseNames(owner), resources);
    }

    private static void AnalyzeReaderInvocation(
        OperationAnalysisContext context,
        IInvocationOperation invocation,
        string methodName,
        ImmutableDictionary<string, ImmutableHashSet<string>> resources)
    {
        if (string.Equals(methodName, "GetAllStrings", StringComparison.Ordinal))
        {
            AnalyzeResourceBase(context, invocation, 0, resources, out _);
            return;
        }

        if (!string.Equals(methodName, "GetString", StringComparison.Ordinal)
            && !string.Equals(methodName, "TryGetString", StringComparison.Ordinal))
            return;

        if (!AnalyzeResourceBase(context, invocation, 0, resources, out string baseName)) return;
        AnalyzeKey(context, invocation, 1, ImmutableArray.Create(baseName), resources);
    }

    private static bool AnalyzeResourceBase(
        OperationAnalysisContext context,
        IInvocationOperation invocation,
        int argumentIndex,
        ImmutableDictionary<string, ImmutableHashSet<string>> resources,
        out string baseName)
    {
        baseName = string.Empty;
        if (!TryGetConstantString(invocation, argumentIndex, out string constantBaseName)) return false;
        if (!constantBaseName.StartsWith(LocalizationPrefix, StringComparison.Ordinal)) return false;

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

        string[] knownBaseNames = baseNames.Where(resources.ContainsKey).ToArray();
        if (knownBaseNames.Length == 0) return;
        if (knownBaseNames.Any(baseName => resources[baseName].Contains(key))) return;

        context.ReportDiagnostic(Diagnostic.Create(
            UnknownKeyRule,
            GetArgumentLocation(invocation, argumentIndex),
            key,
            string.Join(", ", knownBaseNames)));
    }

    private static ImmutableArray<string> InferBaseNames(INamedTypeSymbol owner)
    {
        ImmutableArray<string>.Builder names = ImmutableArray.CreateBuilder<string>();
        HashSet<string> seen = new(StringComparer.Ordinal);
        AddBaseName(owner);

        foreach (AttributeData attribute in owner.GetAttributes())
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
                        if (item.Value is INamedTypeSymbol resourceType)
                            AddBaseName(resourceType);
                    }
                }
                else if (argument.Value is INamedTypeSymbol resourceType)
                {
                    AddBaseName(resourceType);
                }
            }
        }

        return names.ToImmutable();

        void AddBaseName(INamedTypeSymbol type)
        {
            string resourceBaseName = $"{type.ContainingNamespace.ToDisplayString()}.{type.Name}";
            string lookupBaseName = ResourceNaming.ToLookupBaseName(resourceBaseName);
            if (seen.Add(lookupBaseName)) names.Add(lookupBaseName);
        }
    }

    private static bool TryGetConstantString(
        IInvocationOperation invocation,
        int argumentIndex,
        out string value)
    {
        value = string.Empty;
        if (argumentIndex >= invocation.Arguments.Length) return false;

        IArgumentOperation argument = invocation.Arguments[argumentIndex];
        if (!argument.Value.ConstantValue.HasValue) return false;
        if (argument.Value.ConstantValue.Value is not string constant) return false;

        value = constant;
        return true;
    }

    private static Location GetArgumentLocation(IInvocationOperation invocation, int argumentIndex)
    {
        if (argumentIndex < invocation.Arguments.Length)
            return invocation.Arguments[argumentIndex].Syntax.GetLocation();
        return invocation.Syntax.GetLocation();
    }
}
