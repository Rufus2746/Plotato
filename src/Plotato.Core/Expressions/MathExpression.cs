using System.Globalization;

namespace Plotato.Core.Expressions;

public class MathExpression
{
    private enum TokenType { Number, Variable, Operator, Function, LeftParen, RightParen }

    private readonly record struct Token(TokenType Type, string Text, double Value = 0);

    private readonly Token[] _rpn;

    private MathExpression(Token[] rpn) => _rpn = rpn;

    public static bool TryParse(string expression, out MathExpression? result, out string? error)
    {
        result = null;
        error = null;

        if (string.IsNullOrWhiteSpace(expression))
        {
            error = "Пустое выражение";
            return false;
        }

        try
        {
            var tokens = Tokenize(expression);
            var rpn = ToRpn(tokens);
            result = new MathExpression(rpn);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public double Evaluate(double x)
    {
        Span<double> stack = stackalloc double[64];
        int sp = 0;

        foreach (var token in _rpn)
        {
            switch (token.Type)
            {
                case TokenType.Number:
                    stack[sp++] = token.Value;
                    break;
                case TokenType.Variable:
                    stack[sp++] = x;
                    break;
                case TokenType.Operator:
                    if (token.Text == "neg")
                    {
                        if (sp < 1) return double.NaN;
                        stack[sp - 1] = -stack[sp - 1];
                    }
                    else
                    {
                        if (sp < 2) return double.NaN;
                        double b = stack[--sp];
                        double a = stack[--sp];
                        stack[sp++] = token.Text switch
                        {
                            "+" => a + b,
                            "-" => a - b,
                            "*" => a * b,
                            "/" => a / b,
                            "^" => System.Math.Pow(a, b),
                            _ => double.NaN
                        };
                    }
                    break;
                case TokenType.Function:
                    if (sp < 1) return double.NaN;
                    double v = stack[--sp];
                    stack[sp++] = token.Text switch
                    {
                        "sin" => System.Math.Sin(v),
                        "cos" => System.Math.Cos(v),
                        "tan" => System.Math.Tan(v),
                        "sqrt" => System.Math.Sqrt(v),
                        "abs" => System.Math.Abs(v),
                        "ln" => System.Math.Log(v),
                        "log" => System.Math.Log10(v),
                        "exp" => System.Math.Exp(v),
                        _ => double.NaN
                    };
                    break;
            }
        }

        return sp == 1 ? stack[0] : double.NaN;
    }

    private static List<Token> Tokenize(string expr)
    {
        var tokens = new List<Token>();
        int i = 0;

        while (i < expr.Length)
        {
            char c = expr[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }

            if (char.IsDigit(c) || c == '.')
            {
                int start = i;
                while (i < expr.Length && (char.IsDigit(expr[i]) || expr[i] == '.')) i++;
                string numStr = expr[start..i];
                if (!double.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
                    throw new FormatException($"Некорректное число: {numStr}");
                tokens.Add(new Token(TokenType.Number, numStr, val));
                continue;
            }

            if (char.IsLetter(c))
            {
                int start = i;
                while (i < expr.Length && char.IsLetter(expr[i])) i++;
                string id = expr[start..i].ToLowerInvariant();

                if (id == "x") tokens.Add(new Token(TokenType.Variable, id));
                else if (id == "pi") tokens.Add(new Token(TokenType.Number, id, System.Math.PI));
                else if (id == "e") tokens.Add(new Token(TokenType.Number, id, System.Math.E));
                else if (id is "sin" or "cos" or "tan" or "sqrt" or "abs" or "ln" or "log" or "exp")
                    tokens.Add(new Token(TokenType.Function, id));
                else
                    throw new FormatException($"Неизвестная функция или переменная: {id}");
                continue;
            }

            if (c == '(') { tokens.Add(new Token(TokenType.LeftParen, "(")); i++; continue; }
            if (c == ')') { tokens.Add(new Token(TokenType.RightParen, ")")); i++; continue; }

            if (c is '+' or '-' or '*' or '/' or '^')
            {
                // Проверяем на унарный минус (в начале выражения, после '(' или другого оператора)
                bool isUnary = c == '-' && (tokens.Count == 0 ||
                    tokens[^1].Type is TokenType.Operator or TokenType.LeftParen);

                tokens.Add(new Token(TokenType.Operator, isUnary ? "neg" : c.ToString()));
                i++;
                continue;
            }

            throw new FormatException($"Неожиданный символ: '{c}'");
        }

        return tokens;
    }

    private static Token[] ToRpn(List<Token> tokens)
    {
        var output = new List<Token>();
        var ops = new Stack<Token>();

        foreach (var token in tokens)
        {
            switch (token.Type)
            {
                case TokenType.Number:
                case TokenType.Variable:
                    output.Add(token);
                    break;
                case TokenType.Function:
                    ops.Push(token);
                    break;
                case TokenType.Operator:
                    while (ops.Count > 0 && ops.Peek().Type == TokenType.Operator)
                    {
                        var top = ops.Peek();
                        bool rightAssoc = token.Text is "^" or "neg";
                        if ((!rightAssoc && Precedence(token.Text) <= Precedence(top.Text)) ||
                            (rightAssoc && Precedence(token.Text) < Precedence(top.Text)))
                        {
                            output.Add(ops.Pop());
                        }
                        else break;
                    }
                    ops.Push(token);
                    break;
                case TokenType.LeftParen:
                    ops.Push(token);
                    break;
                case TokenType.RightParen:
                    while (ops.Count > 0 && ops.Peek().Type != TokenType.LeftParen)
                        output.Add(ops.Pop());
                    if (ops.Count == 0) throw new FormatException("Несогласованные скобки");
                    ops.Pop();
                    if (ops.Count > 0 && ops.Peek().Type == TokenType.Function)
                        output.Add(ops.Pop());
                    break;
            }
        }

        while (ops.Count > 0)
        {
            var top = ops.Pop();
            if (top.Type == TokenType.LeftParen) throw new FormatException("Несогласованные скобки");
            output.Add(top);
        }

        return output.ToArray();
    }

    private static int Precedence(string op) => op switch
    {
        "+" or "-" => 1,
        "*" or "/" => 2,
        "neg" => 3,
        "^" => 4,
        _ => 0
    };
}