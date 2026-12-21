using Revit.Linter.Languages.Factories;
using Microsoft.Extensions.Logging;
using UserDiagnosticRule = Revit.Linter.UserDiagnostics.Models.DiagnosticRule;
using Revit.Linter.ConfigurationPath.Abstractions.Services;

namespace Revit.Linter.UserDiagnostics;

internal sealed class UserDiagnosticRegistrationProvider(
    ElementFilterFactory elementFilterFactory,
    ElementFunctionFactory elementFunctionFactory,
    DocumentFilterFactory documentFilterFactory,
    IElementFixPipelineFactory fixPipelineFactory,
    IElementVisualizationPipelineFactory visualizationPipelineFactory,
    IDiagnosticConfigurationService configurationService,
    IDiagnosticConfigurationErrorState configurationErrorState,
    ILogger<UserDiagnosticRegistrationProvider> logger)
    : IDiagnosticRegistrationProvider
{
    public IEnumerable<ElementDiagnosticRegistration> GetElementDiagnostics()
    {
        List<ElementDiagnosticRegistration> registrations = [];
        List<string> errors = [];
        HashSet<string> codes = new(StringComparer.Ordinal);

        foreach (DiagnosticRuleSource source in configurationService.GetRules())
        {
            if (!DiagnosticRuleTypes.TryParse(source.Rule.Type, out DiagnosticRuleType type)
                || type != DiagnosticRuleType.Custom)
                continue;

            UserDiagnosticRule? rule = ToRule(source.Rule);
            if (rule is null || !codes.Add(rule.Code))
                continue;

            string? formulaError = FindFormulaError(rule);
            if (formulaError is not null)
            {
                logger.LogWarning(
                    "Skipping user rule {RuleCode} from {ConfigurationPath}: {FormulaError}",
                    rule.Code, source.Path, formulaError);
                errors.Add($"{Path.GetFileName(source.Path)}: rule '{rule.Code}' was skipped: {formulaError}");
                continue;
            }

            ElementDiagnosticRegistration? registration = TryCreateRegistration(rule, source, errors);
            if (registration is not null)
                registrations.Add(registration);
        }

        if (errors.Count > 0)
            configurationErrorState.AddRuleErrors(errors);

        return registrations;
    }

    public IEnumerable<DocumentDiagnosticRegistration> GetDocumentDiagnostics() => [];

    private string? FindFormulaError(UserDiagnosticRule rule)
    {
        if (!documentFilterFactory.TryValidateBoolean(rule.TakeDocument))
            return DescribeFormulaError("takeDocument", rule.TakeDocument);
        if (!elementFilterFactory.TryValidate(rule.Take))
            return DescribeFormulaError("take", rule.Take);
        if (!elementFunctionFactory.TryValidateBoolean(rule.Check))
            return DescribeFormulaError("check", rule.Check);

        return null;
    }

    private static string DescribeFormulaError(string field, string formula) =>
        $"the {field} formula cannot be compiled: {formula}";

    private ElementDiagnosticRegistration? TryCreateRegistration(
        UserDiagnosticRule rule,
        DiagnosticRuleSource source,
        List<string> errors)
    {
        try
        {
            ElementDiagnosticId identity = new(
                rule.Code, rule.Description,
                rule.Message ?? UserDiagnosticLocalizations.GetString("Default_message"),
                rule.Severity, rule.IsActive,
                rule.IsObsolete, rule.ObsoleteDescription,
                systemTags: DiagnosticTags.ForConfiguredRule(
                    DiagnosticTags.Custom, source.IsExample, source.IsTour, source.IsDebug),
                tags: rule.Tags);
            return new ElementDiagnosticRegistration(
                identity,
                new ElementDiagnostic(elementFunctionFactory) { Identity = identity, Formula = rule.Check },
                new ElementDiagnosticFilter(elementFilterFactory) { Identity = identity, Formula = rule.Take },
                new ElementDiagnosticDocumentFilter(documentFilterFactory)
                    { Identity = identity, Formula = rule.TakeDocument },
                new DiagnosticState(rule.IsActive, rule.Severity, isHidden: source.Rule.IsHidden ?? false),
                CreateFixes(rule, identity, source, errors),
                CreateVisualizations(rule, identity, source, errors),
                source.Path)
            {
                RuleType = DiagnosticRuleType.Custom,
                Documentation = new("User checks", "Пользовательские проверки"),
            };
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Skipping user rule {RuleCode} from {ConfigurationPath}: the rule cannot be registered",
                rule.Code, source.Path);
            errors.Add(
                $"{Path.GetFileName(source.Path)}: rule '{rule.Code}' was skipped: the rule cannot be registered");
            return null;
        }
    }

    private IElementFix[] CreateFixes(
        UserDiagnosticRule rule,
        ElementDiagnosticId identity,
        DiagnosticRuleSource source,
        List<string> errors)
    {
        List<IElementFix> fixes = [];
        foreach (ElementFixPipelineDefinition pipeline in rule.Fixes)
        {
            try
            {
                fixes.Add(fixPipelineFactory.Create(identity, pipeline.Name, pipeline.Steps));
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Skipping fix {FixName} of user rule {RuleCode} from {ConfigurationPath}: {Reason}",
                    pipeline.Name, rule.Code, source.Path, exception.Message);
                errors.Add(
                    $"{Path.GetFileName(source.Path)}: rule '{rule.Code}': fix '{pipeline.Name}' was skipped: " +
                    exception.Message);
            }
        }

        return fixes.ToArray();
    }

    private IElementVisualizationPipeline[] CreateVisualizations(
        UserDiagnosticRule rule,
        ElementDiagnosticId identity,
        DiagnosticRuleSource source,
        List<string> errors)
    {
        List<IElementVisualizationPipeline> visualizations = [];
        foreach (ElementVisualizationPipelineDefinition pipeline in rule.Visualizations)
        {
            try
            {
                visualizations.Add(
                    visualizationPipelineFactory.Create(identity, pipeline.Name, pipeline.Steps));
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Skipping visualization {VisualizationName} of user rule {RuleCode} from {ConfigurationPath}: {Reason}",
                    pipeline.Name, rule.Code, source.Path, exception.Message);
                errors.Add(
                    $"{Path.GetFileName(source.Path)}: rule '{rule.Code}': visualization '{pipeline.Name}' was skipped: " +
                    exception.Message);
            }
        }

        return visualizations.ToArray();
    }

    private static UserDiagnosticRule? ToRule(DiagnosticRule rule)
    {
        if (string.IsNullOrWhiteSpace(rule.Code)
            || string.IsNullOrWhiteSpace(rule.TakeDocument)
            || string.IsNullOrWhiteSpace(rule.Take)
            || string.IsNullOrWhiteSpace(rule.Check))
            return null;

        return new UserDiagnosticRule
        {
            Code = rule.Code ?? string.Empty,
            TakeDocument = rule.TakeDocument ?? string.Empty,
            Take = rule.Take ?? string.Empty,
            Check = rule.Check ?? string.Empty,
            Description = rule.Description ?? string.Empty,
            Message = rule.Message,
            Severity = rule.Severity ?? DiagnosticSeverity.Message,
            IsActive = rule.IsActive ?? true,
            IsObsolete = rule.IsObsolete ?? false,
            ObsoleteDescription = rule.ObsoleteDescription ?? string.Empty,
            Tags = rule.Tags,
            Fixes = rule.Fixes,
            Visualizations = rule.Visualizations.Length > 0
                ? rule.Visualizations
                : [new() { Name = "Show and select", Steps = [new() { Type = "Show" }, new() { Type = "Select" }] }],
        };
    }
}