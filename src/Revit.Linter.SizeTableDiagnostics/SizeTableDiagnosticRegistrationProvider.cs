using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using Revit.Linter.ConfigurationPath.Abstractions.Services;

namespace Revit.Linter.SizeTableDiagnostics;

internal sealed class SizeTableDiagnosticRegistrationProvider(
    IServiceProvider serviceProvider,
    IBuiltInDiagnosticStateProvider builtInStateProvider)
    : IDiagnosticRegistrationProvider
{
    public IEnumerable<DocumentDiagnosticRegistration> GetDocumentDiagnostics()
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        string namespacePrefix = typeof(SizeTableDiagnosticIdCollector).Namespace! + ".";

        IDocumentDiagnostic[] diagnostics =
            CreateImplementations<IDocumentDiagnostic>(assembly, namespacePrefix);
        IDocumentDiagnosticFilter[] filters =
            CreateImplementations<IDocumentDiagnosticFilter>(assembly, namespacePrefix);
        IDocumentFix[] fixes = CreateImplementations<IDocumentFix>(assembly, namespacePrefix);

        foreach (IDocumentDiagnostic diagnostic in diagnostics)
        {
            DocumentDiagnosticId identity = diagnostic.Identity;
            yield return new DocumentDiagnosticRegistration(
                identity,
                diagnostic,
                filters.Single(filter => string.Equals(
                    filter.Identity.Code, identity.Code, StringComparison.Ordinal)),
                builtInStateProvider.GetState(identity.Code, identity.DefaultSeverity, identity.IsActive),
                fixes.Where(fix => string.Equals(
                    fix.Identity.Code, identity.Code, StringComparison.Ordinal)).ToArray(),
                builtInStateProvider.ConfigurationPath)
            {
                Documentation = new("Built-in document checks", "Встроенные проверки документа"),
            };
        }
    }

    public IEnumerable<ElementDiagnosticRegistration> GetElementDiagnostics() => [];

    private T[] CreateImplementations<T>(Assembly assembly, string namespacePrefix) => assembly.GetTypes()
        .Where(type => type.IsClass && !type.IsAbstract && !type.IsNested &&
                       type.Namespace?.StartsWith(namespacePrefix, StringComparison.Ordinal) == true &&
                       typeof(T).IsAssignableFrom(type))
        .Select(type => (T)ActivatorUtilities.CreateInstance(serviceProvider, type))
        .ToArray();
}
