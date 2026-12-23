using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;

namespace Snip.Csvkit.Csvjson.Values;

/// <summary>
/// Python's <c>==</c>, <c>&lt;</c> and <c>&gt;</c> over the values <c>json.loads</c> returns, as csvjson's bounding
/// box compares coordinates (csvjson.py lines 271-281): numbers (<c>bool</c>, <c>int</c>, <c>float</c>) with each
/// other exactly, strings by code point, lists element by element; any other pair raises <c>TypeError</c>.
/// </summary>
internal static class PythonComparison
{
    /// <summary><c>left &lt; right</c>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The result.</returns>
    /// <exception cref="PythonException"><c>TypeError: '&lt;' not supported between instances of ...</c>.</exception>
    public static bool Less(object? left, object? right) => Order(left, right, "<") is int order && order < 0;

    /// <summary><c>left &gt; right</c>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The result.</returns>
    /// <exception cref="PythonException"><c>TypeError: '&gt;' not supported between instances of ...</c>.</exception>
    public static bool Greater(object? left, object? right) => Order(left, right, ">") is int order && order > 0;

    /// <summary><c>left == right</c>: numbers by value, strings, lists and dicts by content, <c>None</c> only with itself.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The result.</returns>
    public static bool AreEqual(object? left, object? right) => (left, right) switch
    {
        (null, null) => true,
        (string a, string b) => string.Equals(a, b, StringComparison.Ordinal),
        (List<object?> a, List<object?> b) => a.Count == b.Count && a.Zip(b).All(pair => AreEqual(pair.First, pair.Second)),
        (PythonDict a, PythonDict b) => a.Count == b.Count && a.Items.All(item => b.ContainsKey(item.Key) && AreEqual(item.Value, b.Get(item.Key))),
        _ => IsNumber(left) && IsNumber(right) && CompareNumbers(left!, right!) == 0,
    };

    /// <summary>The sign of <c>left - right</c>, or <see langword="null"/> when a NaN makes every comparison false.</summary>
    private static int? Order(object? left, object? right, string operation)
    {
        if (IsNumber(left) && IsNumber(right))
        {
            return CompareNumbers(left!, right!);
        }

        return (left, right) switch
        {
            (string a, string b) => CompareCodePoints(a, b),
            (List<object?> a, List<object?> b) => CompareLists(a, b, operation),
            _ => throw new PythonException(
                "TypeError",
                $"'{operation}' not supported between instances of '{PythonTypeNames.TypeName(left)}' and '{PythonTypeNames.TypeName(right)}'"),
        };
    }

    /// <summary><c>list_richcompare</c>: the first pair of items that differ decides, else the shorter list is less.</summary>
    private static int? CompareLists(List<object?> left, List<object?> right, string operation)
    {
        int shorter = Math.Min(left.Count, right.Count);
        int index = 0;
        while (index < shorter && AreEqual(left[index], right[index]))
        {
            index++;
        }

        return index < shorter ? Order(left[index], right[index], operation) : left.Count.CompareTo(right.Count);
    }

    private static bool IsNumber(object? value) => value is bool or BigInteger or double;

    /// <summary>Two numbers compared exactly: <c>bool</c> as <c>int</c>, a float against an int without rounding.</summary>
    private static int? CompareNumbers(object left, object right)
    {
        object a = ToNumber(left);
        object b = ToNumber(right);
        if (a is double number)
        {
            return CompareFloatTo(number, b);
        }

        return b is double other ? -CompareFloatToInteger(other, (BigInteger)a) : ((BigInteger)a).CompareTo((BigInteger)b);
    }

    private static object ToNumber(object value) => value is bool flag ? new BigInteger(flag ? 1 : 0) : value;

    private static int? CompareFloatTo(double number, object other) => other is double right
        ? (double.IsNaN(number) || double.IsNaN(right) ? null : number.CompareTo(right))
        : CompareFloatToInteger(number, (BigInteger)other);

    /// <summary><c>float_richcompare</c> against an <c>int</c>: exact, never through a rounded conversion.</summary>
    private static int? CompareFloatToInteger(double number, BigInteger integer)
    {
        if (!double.IsFinite(number))
        {
            return double.IsNaN(number) ? null : Math.Sign(number);
        }

        double floor = Math.Floor(number);
        int order = new BigInteger(floor).CompareTo(integer);
        return order != 0 ? order : Math.Sign(number - floor);
    }

    private static int CompareCodePoints(string left, string right)
    {
        List<int> a = CodePoints.Of(left);
        List<int> b = CodePoints.Of(right);
        int shorter = Math.Min(a.Count, b.Count);
        int index = 0;
        while (index < shorter && a[index] == b[index])
        {
            index++;
        }

        return index < shorter ? a[index].CompareTo(b[index]) : a.Count.CompareTo(b.Count);
    }
}
