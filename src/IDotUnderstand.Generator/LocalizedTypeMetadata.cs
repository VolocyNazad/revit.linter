using Microsoft.CodeAnalysis;
using System.Collections.Immutable;

namespace IDotUnderstand.Generator;

internal static class LocalizedTypeMetadata
{
    private const string AttributeTypeName = "GenerateLocalizedPropertiesAttribute";

    public static bool TryGetResourceTypes(
        INamedTypeSymbol type,
        LocalizationOptions options,
        out ImmutableArray<ITypeSymbol> resourceTypes)
    {
        ImmutableArray<ITypeSymbol>.Builder builder = ImmutableArray.CreateBuilder<ITypeSymbol>();
        bool found = false;
        foreach (AttributeData attribute in type.GetAttributes())
        {
            if (!IsLocalizationAttribute(attribute.AttributeClass, options)) continue;

            found = true;
            foreach (TypedConstant argument in attribute.ConstructorArguments)
            {
                if (argument.Kind == TypedConstantKind.Array)
                {
                    foreach (TypedConstant item in argument.Values)
                    {
                        if (item.Value is ITypeSymbol resourceType)
                            builder.Add(resourceType);
                    }
                }
                else if (argument.Value is ITypeSymbol resourceType)
                {
                    builder.Add(resourceType);
                }
            }
        }

        resourceTypes = found ? builder.ToImmutable() : ImmutableArray<ITypeSymbol>.Empty;
        return found;
    }

    private static bool IsLocalizationAttribute(INamedTypeSymbol? attributeClass, LocalizationOptions options)
    {
        if (attributeClass is null) return false;
        if (!string.Equals(attributeClass.Name, AttributeTypeName, StringComparison.Ordinal)) return false;

        string namespaceName = attributeClass.ContainingNamespace.IsGlobalNamespace
            ? string.Empty
            : attributeClass.ContainingNamespace.ToDisplayString();
        return string.Equals(namespaceName, options.RuntimeNamespace, StringComparison.Ordinal);
    }
}
