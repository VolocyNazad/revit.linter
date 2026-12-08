using Autodesk.Revit.DB;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.CollisionDiagnostics.Infrastructure.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DocumentQueries.Abstractions.Services;
using Revit.Linter.Languages.Factories;
using CollisionElementDiagnostic = Revit.Linter.CollisionDiagnostics.ElementDiagnostic;

namespace Revit.Linter.Testing;

/// <summary>Builds the collision diagnostic the collision tests configure per case.</summary>
internal static class CollisionDiagnosticFactory
{
    public static CollisionElementDiagnostic Create(
        string takeFormula,
        string groupByFormula,
        bool includeLinks = false,
        bool ignoreConnectedElements = false,
        bool ignoreNestedFamilies = false,
        bool ignoreInsulationHostCollisions = true,
        Func<Solid, Solid, double?>? intersectionVolume = null,
        string identityMessage = "Message")
    {
        // A new query service per diagnostic: the test cache never invalidates on transactions.
        IDocumentQueryService queries = TestDocumentQueries.Create();
        FormulaCompilationNotifier notifier = new();
        return new CollisionElementDiagnostic(
            new ElementFilterFactory(NullLogger<ElementFilterFactory>.Instance, notifier),
            new ElementFunctionFactory(NullLogger<ElementFunctionFactory>.Instance, notifier),
            new GetElementBoundingBoxService(queries),
            new GetElementGeometryService(queries),
            new GetConnectedElementIdsService(queries),
            queries,
            NullLogger<CollisionElementDiagnostic>.Instance)
        {
            Identity = new ElementDiagnosticId(
                "CLSN-TEST", "Description", identityMessage, DiagnosticSeverity.Warning, true, false, ""),
            TakeFormula = takeFormula,
            GroupByFormula = groupByFormula,
            IncludeLinks = includeLinks,
            IgnoreConnectedElements = ignoreConnectedElements,
            IgnoreNestedFamilies = ignoreNestedFamilies,
            IgnoreInsulationHostCollisions = ignoreInsulationHostCollisions,
            IntersectionVolume = intersectionVolume,
        };
    }

    private sealed class FormulaCompilationNotifier : IFormulaCompilationNotifier
    {
        public void Notify()
        {
            // Compilation failures are not part of what these tests assert.
        }
    }
}
