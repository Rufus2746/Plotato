using System.Numerics;
using Plotato.Core.Expressions;

namespace Plotato.Core.Graphs;

public class FunctionGraph
{
    public string ExpressionText { get; private set; } = string.Empty;
    public Vector4 Color { get; set; } = new(0.22f, 0.55f, 0.27f, 1.0f);
    public bool IsVisible { get; set; } = true;

    public MathExpression? Compiled { get; private set; }
    public string? ErrorMessage { get; private set; }

    public FunctionGraph(string expression, Vector4 color)
    {
        Color = color;
        SetExpression(expression);
    }

    public void SetExpression(string expression)
    {
        ExpressionText = expression;
        if (MathExpression.TryParse(expression, out var compiled, out var error))
        {
            Compiled = compiled;
            ErrorMessage = null;
        }
        else
        {
            Compiled = null;
            ErrorMessage = error;
        }
    }
}