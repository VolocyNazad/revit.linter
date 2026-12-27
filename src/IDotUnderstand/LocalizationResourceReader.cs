using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace IDotUnderstand;

/// <summary>
/// Reads localized strings from resources embedded in the localization assembly.
/// </summary>
public static class LocalizationResourceReader
{
    private static Assembly? _lastSelectedAssembly;
    private static readonly object ResolutionLock = new();
    private static readonly List<Assembly> SelectedAssemblies = [];
    private static readonly ConcurrentDictionary<string, Assembly> ResourceAssemblies = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<(string BaseName, string Culture), IReadOnlyDictionary<string, string>> Resources = new();
    private const int MaxReportedMissingKeys = 1024;
    private static readonly ConcurrentDictionary<(string BaseName, string Key), byte> ReportedMissingKeys = new();
    private static int _resolutionVersion;

    /// <summary>
    /// Raised once per missing resource base name and key pair when a lookup falls through to the invariant
    /// resource and still finds no value. Lookup still returns the key so callers keep their fallback contract.
    /// </summary>
    public static event EventHandler<LocalizationMissingKeyEventArgs>? MissingKey;

    /// <summary>Gets the most recently selected resource assembly, or the runtime assembly when none was selected.</summary>
    public static Assembly ResourceAssembly =>
        Volatile.Read(ref _lastSelectedAssembly) ?? typeof(LocalizationResourceReader).Assembly;

    /// <summary>Registers an assembly whose embedded resources and satellites the reader may resolve.</summary>
    /// <param name="resourceAssembly">The assembly that embeds the neutral resources.</param>
    /// <remarks>
    /// Optional when the reader can find resource assemblies by convention or among loaded assemblies.
    /// Multiple assemblies may be registered for scenarios with more than one localization scope; the
    /// most recently registered assembly is checked first and the previous registrations remain available.
    /// Registration clears the reader caches, so unresolved lookups are retried against the new state.
    /// </remarks>
    public static void UseResourcesFrom(Assembly resourceAssembly)
    {
        if (resourceAssembly is null) throw new ArgumentNullException(nameof(resourceAssembly));
        lock (ResolutionLock)
        {
            SelectedAssemblies.Remove(resourceAssembly);
            SelectedAssemblies.Add(resourceAssembly);
            Volatile.Write(ref _lastSelectedAssembly, resourceAssembly);
            _resolutionVersion++;
            ResourceAssemblies.Clear();
            Resources.Clear();
            ReportedMissingKeys.Clear();
        }
    }

    /// <summary>Registers the assembly of the marker type whose embedded resources the reader may resolve.</summary>
    /// <param name="markerType">A type declared in the assembly that embeds the neutral resources.</param>
    /// <remarks>
    /// Optional when the reader can find resource assemblies by convention or among loaded assemblies.
    /// Multiple assemblies may be registered for scenarios with more than one localization scope.
    /// </remarks>
    public static void UseResourcesFrom(Type markerType)
    {
        if (markerType is null) throw new ArgumentNullException(nameof(markerType));
        UseResourcesFrom(markerType.Assembly);
    }

    /// <summary>
    /// Gets a localized string using the current UI culture and its parent cultures.
    /// </summary>
    /// <param name="baseName">The fully qualified base name of the resource set.</param>
    /// <param name="key">The resource key.</param>
    /// <returns>The localized value, or <paramref name="key"/> when no resource exists.</returns>
    public static string GetString(string baseName, string key)
    {
        _ = TryGetString(baseName, key, out string value);
        return value;
    }

    /// <summary>
    /// Attempts to get a localized string using the current UI culture and its parent cultures.
    /// </summary>
    /// <param name="baseName">The fully qualified base name of the resource set.</param>
    /// <param name="key">The resource key.</param>
    /// <param name="value">The localized value when found; otherwise, <paramref name="key"/>.</param>
    /// <returns><see langword="true"/> when a resource was found; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetString(string baseName, string key, out string value)
    {
        for (CultureInfo culture = CultureInfo.CurrentUICulture; !string.IsNullOrEmpty(culture.Name); culture = culture.Parent)
        {
            if (GetResources(baseName, culture).TryGetValue(key, out string? localizedValue))
            {
                value = localizedValue;
                return true;
            }
        }

        if (GetResources(baseName, CultureInfo.InvariantCulture).TryGetValue(key, out string? fallback))
        {
            value = fallback;
            return true;
        }

        value = key;
        ReportMissingKey(baseName, key);
        return false;
    }

    /// <summary>
    /// Enumerates the distinct localized strings in a resource set for the current UI culture.
    /// </summary>
    /// <param name="baseName">The fully qualified base name of the resource set.</param>
    /// <param name="includeParentCultures">
    /// A value indicating whether strings from parent cultures are included before invariant-culture fallbacks.
    /// </param>
    /// <returns>The localized key-value pairs, with values from more specific cultures taking precedence.</returns>
    public static IEnumerable<KeyValuePair<string, string>> GetAllStrings(string baseName, bool includeParentCultures)
    {
        HashSet<string> keys = new(StringComparer.Ordinal);
        CultureInfo culture = CultureInfo.CurrentUICulture;
        while (!string.IsNullOrEmpty(culture.Name))
        {
            foreach (KeyValuePair<string, string> resource in GetResources(baseName, culture)
                         .Where(resource => keys.Add(resource.Key)))
            {
                yield return resource;
            }

            if (!includeParentCultures) break;
            culture = culture.Parent;
        }

        foreach (KeyValuePair<string, string> resource in GetResources(baseName, CultureInfo.InvariantCulture)
                     .Where(resource => keys.Add(resource.Key)))
        {
            yield return resource;
        }
    }

    private static void ReportMissingKey(string baseName, string key)
    {
        EventHandler<LocalizationMissingKeyEventArgs>? handler = MissingKey;
        if (handler is null) return;
        if (ReportedMissingKeys.Count >= MaxReportedMissingKeys)
            ReportedMissingKeys.Clear();
        if (!ReportedMissingKeys.TryAdd((baseName, key), 0)) return;

        try
        {
            handler.Invoke(null, new LocalizationMissingKeyEventArgs(
                baseName,
                key,
                CultureInfo.CurrentUICulture));
        }
        catch (Exception)
        {
            // Reporting a missing resource must never change the lookup fallback contract.
        }
    }

    private static IReadOnlyDictionary<string, string> GetResources(string baseName, CultureInfo culture) =>
        Resources.GetOrAdd((baseName, culture.Name), static item => ReadResources(item.BaseName, item.Culture));

    private static Assembly ResolveResourceAssembly(string baseName)
    {
        if (ResourceAssemblies.TryGetValue(baseName, out Assembly? cached)) return cached;

        while (true)
        {
            Assembly[] selected;
            int version;
            lock (ResolutionLock)
            {
                if (ResourceAssemblies.TryGetValue(baseName, out cached)) return cached;
                selected = SelectedAssemblies.ToArray();
                version = _resolutionVersion;
            }

            Assembly? resourceAssembly = FindInSelectedAssemblies(selected, baseName)
                ?? FindInLoadedAssemblies(baseName)
                ?? FindByConvention(baseName);

            lock (ResolutionLock)
            {
                if (version != _resolutionVersion) continue;
                if (ResourceAssemblies.TryGetValue(baseName, out cached)) return cached;
                if (resourceAssembly is null)
                    return Volatile.Read(ref _lastSelectedAssembly)
                        ?? typeof(LocalizationResourceReader).Assembly;

                ResourceAssemblies[baseName] = resourceAssembly;
                return resourceAssembly;
            }
        }
    }

    private static Assembly? FindInSelectedAssemblies(Assembly[] selected, string baseName)
    {
        for (int index = selected.Length - 1; index >= 0; index--)
        {
            Assembly assembly = selected[index];
            if (HasResource(assembly, baseName)) return assembly;
        }

        return null;
    }

    private static Assembly? FindInLoadedAssemblies(string baseName) =>
        AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => HasResource(assembly, baseName));

    private static Assembly? FindByConvention(string baseName)
    {
        string prefix = baseName;
        while (true)
        {
            int separator = prefix.LastIndexOf('.');
            if (separator <= 0) return null;
            prefix = prefix.Substring(0, separator);

            Assembly? candidate = LoadConventionCandidate(prefix + ".Resources", baseName)
                ?? LoadConventionCandidate(prefix, baseName);
            if (candidate is not null) return candidate;
        }
    }

    private static Assembly? LoadConventionCandidate(string candidateName, string baseName)
    {
        try
        {
            Assembly candidate = Assembly.Load(new AssemblyName(candidateName));
            if (HasResource(candidate, baseName)) return candidate;
        }
        catch (Exception exception) when (IsAssemblyLoadFailure(exception))
        {
            // The assembly may exist beside the application without being listed in its deps file.
        }

        try
        {
            string candidatePath = Path.Combine(AppContext.BaseDirectory, $"{candidateName}.dll");
            if (!File.Exists(candidatePath)) return null;
            Assembly candidate = Assembly.LoadFrom(candidatePath);
            return HasResource(candidate, baseName) ? candidate : null;
        }
        catch (Exception exception) when (IsAssemblyLoadFailure(exception))
        {
            // The next convention candidate may still be the resource assembly.
        }

        return null;
    }

    private static bool HasResource(Assembly assembly, string baseName)
    {
        if (assembly.IsDynamic) return false;

        try
        {
            using Stream? stream = assembly.GetManifestResourceStream($"{baseName}.resources");
            return stream is not null;
        }
        catch (Exception exception) when (exception is NotSupportedException || IsAssemblyLoadFailure(exception))
        {
            return false;
        }
    }

    private static bool IsAssemblyLoadFailure(Exception exception) =>
        exception is FileNotFoundException
            or FileLoadException
            or BadImageFormatException
            or ArgumentException
            or IOException;

    private static Dictionary<string, string> ReadResources(string baseName, string cultureName)
    {
        Assembly assembly = ResolveResourceAssembly(baseName);
        if (!string.IsNullOrEmpty(cultureName))
        {
            Assembly? satellite = LoadSatelliteAssembly(assembly, cultureName);
            if (satellite is null) return new();
            assembly = satellite;
        }

        string resourceName = $"{baseName}.resources";
        using Stream? stream = assembly.GetManifestResourceStream(resourceName)
            ?? (string.IsNullOrEmpty(cultureName)
                ? null
                : assembly.GetManifestResourceStream($"{baseName}.{cultureName}.resources"));
        if (stream is null) return new();

        using ResourceReader reader = new(stream);
        Dictionary<string, string> values = new(StringComparer.Ordinal);
        foreach (System.Collections.DictionaryEntry entry in reader)
        {
            if (entry.Key is string key && entry.Value is string value) values[key] = value;
        }
        return values;
    }

    private static Assembly? LoadSatelliteAssembly(Assembly assembly, string cultureName)
    {
        try
        {
            return assembly.GetSatelliteAssembly(CultureInfo.GetCultureInfo(cultureName));
        }
        catch (Exception exception) when (IsAssemblyLoadFailure(exception))
        {
            return LoadSatelliteAssemblyFromFile(assembly, cultureName);
        }
    }

    private static Assembly? LoadSatelliteAssemblyFromFile(Assembly assembly, string cultureName)
    {
        string location = assembly.Location;
        if (string.IsNullOrEmpty(location)) return null;

        string? directory = Path.GetDirectoryName(location);
        if (string.IsNullOrEmpty(directory)) return null;

        string satellitePath = Path.Combine(directory, cultureName, $"{assembly.GetName().Name}.resources.dll");
        if (!File.Exists(satellitePath)) return null;

        try
        {
            return Assembly.LoadFrom(satellitePath);
        }
        catch (Exception exception) when (IsAssemblyLoadFailure(exception))
        {
            return null;
        }
    }
}
