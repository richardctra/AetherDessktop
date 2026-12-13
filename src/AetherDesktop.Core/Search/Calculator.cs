using System.Globalization;

namespace AetherDesktop.Core.Search;

public sealed class Calculator
{
    private readonly string expression;
    private int position;
    private Calculator(string input) => expression = input;

    public static bool TryEvaluate(string input, out decimal value)
    {
        value = 0;
        if (input.Length is 0 or > 256 || input.Any(c => !"0123456789 .,+-*/()%".Contains(c))) return false;
        try
        {
            var parser = new Calculator(input);
            var result = parser.Sum();
            parser.SkipSpaces();
            if (parser.position != input.Length) return false;
            value = result;
            return true;
        }
        catch (Exception ex) when (ex is FormatException or ArithmeticException) { return false; }
    }

    private void SkipSpaces()
    {
        while (position < expression.Length && expression[position] == ' ') position++;
    }

    private bool Take(char c)
    {
        SkipSpaces();
        if (position == expression.Length || expression[position] != c) return false;
        position++;
        return true;
    }

    private decimal Sum()
    {
        var value = Product();
        while (true)
        {
            if (Take('+')) value += Product();
            else if (Take('-')) value -= Product();
            else return value;
        }
    }

    private decimal Product()
    {
        var value = Factor();
        while (true)
        {
            if (Take('*')) value *= Factor();
            else if (Take('/')) value /= Factor();
            else return value;
        }
    }

    private decimal Factor()
    {
        if (Take('-')) return -Factor();
        if (Take('+')) return Factor();
        decimal value;
        if (Take('('))
        {
            value = Sum();
            if (!Take(')')) throw new FormatException();
        }
        else
        {
            var start = position;
            while (position < expression.Length && (char.IsAsciiDigit(expression[position]) ||
                expression[position] is '.' or ',')) position++;
            value = decimal.Parse(expression[start..position].Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture);
        }
        return Take('%') ? value / 100m : value;
    }
}
