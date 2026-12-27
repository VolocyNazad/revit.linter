using Microsoft.CodeAnalysis.Diagnostics;

namespace IDotUnderstand.Generator;

/// <summary>Describes the repository-specific names the localization generator and analyzer operate on.</summary>
internal sealed record LocalizationOptions
{
    private const string RootNamespaceProperty = "LocalizationRootNamespace";
    private const string LocalizationNamespaceProperty = "LocalizationNamespace";
    private const string RuntimeNamespaceProperty = "LocalizationRuntimeNamespace";
    private const string LocalizationAssemblyNameProperty = "LocalizationAssemblyName";
    private const string SourceFolderProperty = "LocalizationSourceFolder";

    /// <summary>Initializes the options from the analyzer configuration values.</summary>
    /// <param name="rootNamespace">The root namespace of the product, for example <c>Contoso</c>.</param>
    /// <param name="localizationNamespace">The resource base-name prefix and root namespace of the resource assembly.</param>
    /// <param name="runtimeNamespace">The namespace of the localization runtime types read by generated code.</param>
    /// <param name="localizationAssemblyName">The project and assembly that embeds the resources.</param>
    /// <param name="sourceFolder">The repository folder whose project folders contain the resource files.</param>
    public LocalizationOptions(
        string rootNamespace,
        string localizationNamespace,
        string runtimeNamespace,
        string localizationAssemblyName,
        string sourceFolder)
    {
        RootNamespace = rootNamespace;
        LocalizationNamespace = localizationNamespace;
        RuntimeNamespace = runtimeNamespace;
        LocalizationAssemblyName = localizationAssemblyName;
        SourceFolder = sourceFolder;

        ReaderType = $"{runtimeNamespace}.LocalizationResourceReader";
        ResourcePrefix = $"{localizationNamespace}.";
        RootProjectPrefix = $"{rootNamespace}.";
        SourceFolderPrefix = sourceFolder.Trim('/', '\\') + "/";
    }

    /// <summary>Gets the root namespace of the product, for example <c>Contoso</c>.</summary>
    public string RootNamespace { get; }

    /// <summary>Gets the resource base-name prefix and root namespace of the resource assembly.</summary>
    public string LocalizationNamespace { get; }

    /// <summary>Gets the namespace of the localization runtime types read by generated code.</summary>
    public string RuntimeNamespace { get; }

    /// <summary>Gets the project and assembly that embed the resources.</summary>
    public string LocalizationAssemblyName { get; }

    /// <summary>Gets the repository folder whose project folders contain the resource files.</summary>
    public string SourceFolder { get; }

    /// <summary>Gets the fully qualified name of the runtime reader.</summary>
    public string ReaderType { get; }

    /// <summary>Gets the prefix of every resource base name.</summary>
    public string ResourcePrefix { get; }

    /// <summary>Gets the prefix of a project that belongs to the product.</summary>
    public string RootProjectPrefix { get; }

    /// <summary>Gets the normalized source folder prefix used to match resource paths.</summary>
    public string SourceFolderPrefix { get; }

    /// <summary>Reads the options from the compiler-visible MSBuild properties.</summary>
    /// <param name="provider">The analyzer configuration options of the compilation.</param>
    /// <param name="options">The parsed options when the required properties are present.</param>
    /// <returns><see langword="true"/> when the required properties are present; otherwise, <see langword="false"/>.</returns>
    public static bool TryFrom(AnalyzerConfigOptionsProvider provider, out LocalizationOptions options) =>
        TryFrom(provider.GlobalOptions, out options);

    /// <summary>Reads the options from one analyzer configuration option set.</summary>
    /// <param name="compilerOptions">The global analyzer configuration options.</param>
    /// <param name="options">The parsed options when the required properties are present.</param>
    /// <returns><see langword="true"/> when the required properties are present; otherwise, <see langword="false"/>.</returns>
    public static bool TryFrom(AnalyzerConfigOptions compilerOptions, out LocalizationOptions options)
    {
        string? rootNamespace = Read(compilerOptions, RootNamespaceProperty);
        string? localizationNamespace = Read(compilerOptions, LocalizationNamespaceProperty);
        if (rootNamespace is null || localizationNamespace is null)
        {
            options = null!;
            return false;
        }

        string runtimeNamespace = Read(compilerOptions, RuntimeNamespaceProperty) ?? localizationNamespace;
        string localizationAssemblyName =
            Read(compilerOptions, LocalizationAssemblyNameProperty) ?? $"{localizationNamespace}.Resources";
        string sourceFolder = Read(compilerOptions, SourceFolderProperty) ?? "src";
        options = new(rootNamespace, localizationNamespace, runtimeNamespace, localizationAssemblyName, sourceFolder);
        return true;
    }

    private static string? Read(AnalyzerConfigOptions options, string propertyName) =>
        options.TryGetValue($"build_property.{propertyName}", out string? value)
        && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;
}
