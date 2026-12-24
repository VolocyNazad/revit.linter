using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Languages.Languages;
using StringToExpression;
using System.Linq.Expressions;

namespace Revit.Linter.Languages.Factories;

/// <summary>Compiles document formulas into predicates over a Revit document.</summary>
/// <param name="logger">Receives a warning for a formula that cannot be compiled.</param>
/// <param name="notifier">Tells the user that a formula could not be compiled.</param>
public sealed class DocumentFilterFactory(
    ILogger<DocumentFilterFactory> logger,
    IFormulaCompilationNotifier notifier)
{
    private static (ParameterExpression Document, Language Language)? _grammar;

    /// <summary>Compiles <paramref name="formula"/> into a document predicate.</summary>
    /// <param name="formula">The formula in the document grammar.</param>
    /// <returns>The compiled predicate.</returns>
    /// <remarks>
    /// A formula that cannot be compiled is logged and reported through the notifier, and the returned
    /// predicate rejects every document.
    /// </remarks>
    public Func<Document, bool> Create(string formula) => FormulaCompilation.CompileOrFallback<Func<Document, bool>>(
        () => Compile(formula, static expression => expression).Compile(),
        _ => false, formula, logger, notifier);

    /// <summary>Compiles a document condition formula into a boolean predicate.</summary>
    /// <param name="formula">The formula in the document grammar.</param>
    /// <param name="fallback">The value returned when the formula cannot be compiled.</param>
    /// <returns>The compiled predicate.</returns>
    /// <remarks>
    /// A document condition evaluates to a <see langword="bool"/>; a boxed boolean is accepted as well,
    /// because <c>if</c> expressions produce one at run time. A formula whose root type is
    /// <see cref="object"/> is therefore converted to <see cref="bool"/> in the expression tree, and a value
    /// of any other run-time type fails the predicate evaluation.
    /// </remarks>
    public Func<Document, bool> CreateBoolean(string formula, bool fallback) =>
        FormulaCompilation.CompileOrFallback<Func<Document, bool>>(
            () => Compile(formula, ConvertRootToBoolean).Compile(),
            _ => fallback, formula, logger, notifier);

    /// <summary>Determines whether <paramref name="formula"/> compiles into a document condition.</summary>
    /// <param name="formula">The formula in the document grammar.</param>
    /// <returns><see langword="true"/> when the formula compiles; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Uses the same conversion as <see cref="CreateBoolean"/>: a root value typed as <see cref="object"/>
    /// is therefore converted to <see langword="bool"/> in the expression tree, and a value of any other
    /// run-time type fails the predicate evaluation.
    /// </remarks>
    public bool TryValidateBoolean(string formula) =>
        FormulaCompilation.TryCompile(
            () => Compile(formula, ConvertRootToBoolean).Compile(),
            formula, logger);

    private static Expression ConvertRootToBoolean(Expression expression) =>
        expression.Type == typeof(object)
            ? Expression.Convert(expression, typeof(bool))
            : expression;

    /// <summary>Determines whether <paramref name="formula"/> compiles into a document predicate.</summary>
    /// <param name="formula">The formula in the document grammar.</param>
    /// <returns><see langword="true"/> when the formula compiles; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// The configuration load path uses this check to skip a rule whose formula is invalid and to report
    /// the problem with the rule code and formula text. A failure is only logged here, without the generic
    /// notification that <see cref="Create"/> publishes for a fallback at runtime.
    /// </remarks>
    public bool TryValidate(string formula) =>
        FormulaCompilation.TryCompile(
            () => Compile(formula, static expression => expression).Compile(),
            formula, logger);

    private static Expression<Func<Document, bool>> Compile(
        string formula, Func<Expression, Expression> convert)
    {
        (ParameterExpression document, Language language) = GetGrammar();
        return Expression.Lambda<Func<Document, bool>>(convert(language.Parse(formula)), document);
    }

    private static (ParameterExpression Document, Language Language) GetGrammar() =>
        _grammar ??= CreateGrammar();

    private static (ParameterExpression Document, Language Language) CreateGrammar()
    {
        ParameterExpression document = Expression.Parameter(typeof(Document));
        return (document, new Language(LanguageDefinitions.CreateForDocument(document)));
    }
}
