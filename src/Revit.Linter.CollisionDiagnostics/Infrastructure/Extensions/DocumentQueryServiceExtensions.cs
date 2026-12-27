using Revit.Linter.DocumentQueries.Abstractions.Models;
using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.CollisionDiagnostics.Infrastructure.Extensions;

internal static class DocumentQueryServiceExtensions
{
    // Separates the parts of a composite cache argument; it cannot occur in a formula or a group value
    // typed by a user, so two different part lists never produce the same argument.
    internal const string ArgumentSeparator = "\u001F";

    // Guards the bounding-box path: elements without geometry are skipped upstream (they yield
    // no solids and stay out of the collision groups), so a missing geometry here means
    // the rule selected an element it cannot visualize or compare, and the rule must fail loudly.
    public static GeometryElement GetRequiredGeometry(
        this IDocumentQueryService documentQueries, Element element, View? view)
        => documentQueries.GetGeometry(element, view)
           ?? throw new InvalidOperationException($"Element {element.Id} has no geometry.");

    /// <summary>Gets a cached collision query, creating it on a miss.</summary>
    /// <param name="documentQueries">The document query service.</param>
    /// <param name="document">The queried document.</param>
    /// <param name="view">The view the query is limited to, or <see langword="null"/> for the whole document.</param>
    /// <param name="query">The collision query to cache.</param>
    /// <param name="compute">Creates the value on a cache miss.</param>
    /// <param name="argument">The prebuilt cache argument, or <see langword="null"/> for a query without one.</param>
    /// <returns>The cached or newly created value.</returns>
    /// <remarks>
    /// The keys carry the rule formulas rather than the rule code: rules with the same formulas share
    /// the collected elements and groups, and rules with different formulas never read each other's.
    /// The argument is already joined by the caller, because these queries are looked up once per
    /// target element and joining a <c>params</c> array here would allocate on every lookup.
    /// </remarks>
    public static T GetCached<T>(
        this IDocumentQueryService documentQueries,
        Document document,
        View? view,
        CollisionQuery query,
        Func<T> compute,
        string? argument = null) =>
        documentQueries.GetOrCreate<T, Func<T>>(
            DocumentQueryKey.Create(document, query.CacheName(), view, argument: argument),
            compute,
            static typedCompute => typedCompute());

    /// <summary>Gets a cached collision query, creating it from <paramref name="state"/> on a miss.</summary>
    /// <typeparam name="T">The cached value type.</typeparam>
    /// <typeparam name="TState">The call-site state passed to <paramref name="compute"/>.</typeparam>
    /// <param name="documentQueries">The document query service.</param>
    /// <param name="document">The queried document.</param>
    /// <param name="view">The view the query is limited to, or <see langword="null"/> for the whole document.</param>
    /// <param name="query">The collision query to cache.</param>
    /// <param name="state">The state passed to <paramref name="compute"/> on a cache miss.</param>
    /// <param name="compute">Creates the value on a cache miss.</param>
    /// <param name="argument">The prebuilt cache argument, or <see langword="null"/> for a query without one.</param>
    /// <returns>The cached or newly created value.</returns>
    public static T GetCached<T, TState>(
        this IDocumentQueryService documentQueries,
        Document document,
        View? view,
        CollisionQuery query,
        TState state,
        Func<TState, T> compute,
        string? argument = null) =>
        documentQueries.GetOrCreate<T, TState>(
            DocumentQueryKey.Create(document, query.CacheName(), view, argument: argument), state, compute);

    /// <summary>Joins two parts into one collision cache argument.</summary>
    /// <param name="first">The first part.</param>
    /// <param name="second">The second part.</param>
    /// <returns>The combined argument.</returns>
    public static string CombineArguments(string first, string second) =>
        string.Concat(first, ArgumentSeparator, second);
}
