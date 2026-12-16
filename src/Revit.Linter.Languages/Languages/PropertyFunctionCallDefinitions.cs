using Revit.Linter.Languages.Utils;
using StringToExpression.GrammerDefinitions;
using System.Linq.Expressions;
using System.Reflection;

namespace Revit.Linter.Languages.Languages;

internal static class PropertyFunctionCallDefinitions
{
    private static Dictionary<string, string> NameDictionary { get; } = new()
    {
        ["PROPERTY"] = "property",
    };

    private static Dictionary<string, string> RegexDictionary { get; } = NameDictionary
        .ToDictionary(i => i.Key, i => $@"{i.Value}\(");

    public static FunctionCallDefinition[] Get(Expression elementExpression)
    => [
        new FunctionCallDefinition(
            name:  NameDictionary["PROPERTY"],
            regex: RegexDictionary["PROPERTY"],
            argumentTypes: [typeof(string)],
            expressionBuilder: parameters => {
                Expression propertyNameExpression = parameters[0];
                MethodInfo getPropertyValue = typeof(ReflectionUtils).GetMethod(
                    nameof(ReflectionUtils.GetPropertyValue), [typeof(object), typeof(string)])
                    ?? throw new InvalidOperationException(
                        $"Method {nameof(ReflectionUtils.GetPropertyValue)} was not found on {typeof(ReflectionUtils)}.");
                if (propertyNameExpression is ConstantExpression { Value: string propertyName })
                {
                    var prop = elementExpression.Type.GetProperty(propertyName);
                    if (prop is not null)
                        return Expression.Property(elementExpression, propertyName);

                    return Expression.Call(
                        getPropertyValue,
                        elementExpression,
                        Expression.Constant(propertyName)
                    );
                }

                return Expression.Call(
                    getPropertyValue,
                    elementExpression,
                    propertyNameExpression
                );
            }
        ),
    ];
}
