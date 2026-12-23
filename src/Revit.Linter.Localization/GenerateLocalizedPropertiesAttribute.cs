namespace Revit.Linter.Localization;

/// <summary>
/// Generates strongly typed localization members for the annotated class from the neutral resource file
/// whose resource base name matches the class namespace and name.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class GenerateLocalizedPropertiesAttribute : Attribute
{
    /// <summary>Initializes a new attribute instance that uses only the annotated type's own resource.</summary>
    public GenerateLocalizedPropertiesAttribute()
    {
        ResourceTypes = [];
    }

    /// <summary>
    /// Initializes a new attribute instance with additional resource types.
    /// </summary>
    /// <param name="resourceTypes">
    /// Additional types whose neutral resource files provide fallback keys when the resource of the annotated
    /// type has no matching key. Sources are searched in argument order after the annotated type's own resource.
    /// </param>
    public GenerateLocalizedPropertiesAttribute(params Type[] resourceTypes)
    {
        ResourceTypes = resourceTypes ?? [];
    }

    /// <summary>Gets the additional types whose resource files provide fallback keys.</summary>
    public Type[] ResourceTypes { get; }
}
