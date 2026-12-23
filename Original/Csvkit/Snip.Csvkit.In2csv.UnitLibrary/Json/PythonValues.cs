using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv.Json;

/// <summary>
/// Python's <c>str()</c>, <c>repr()</c>, truth value and type name of the values a JSON document decodes to:
/// <see langword="null"/> (None), <see cref="bool"/>, <see cref="BigInteger"/> (int), <see cref="double"/> (float),
/// <see cref="PythonDecimal"/> (<c>decimal.Decimal</c>), <see cref="string"/>, a list and a <see cref="PythonDict"/>, which in2csv's
/// <c>object_pairs_hook=OrderedDict</c> makes an <c>OrderedDict</c>.
/// </summary>
internal static class PythonValues
{
    /// <summary><c>type(value)</c>'s <c>tp_name</c>, as CPython words it in a <c>TypeError</c> or <c>AttributeError</c>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The type's name.</returns>
    public static string TypeName(object? value) => value is PythonDict ? "collections.OrderedDict" : PythonTypeNames.TypeName(value);

    /// <summary><c>str(value)</c>: a string as it is, a decimal as its digits, anything else as its <c>repr</c>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Python's text for the value.</returns>
    public static string Str(object? value) => value switch
    {
        string text => text,
        PythonDecimal number => number.ToString(),
        _ => Repr(value),
    };

    /// <summary>
    /// <c>repr(value)</c>, with CPython 3.12's <c>OrderedDict({'key': value})</c> (<c>OrderedDict()</c> when empty)
    /// and <c>Decimal('1.5')</c>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>Python's representation.</returns>
    public static string Repr(object? value) => value switch
    {
        null => "None",
        bool flag => flag ? "True" : "False",
        BigInteger number => number.ToString(CultureInfo.InvariantCulture),
        double number => PythonFloat.Repr(number),
        _ => ReprOfObject(value),
    };

    /// <summary>Python's truth value: None, False, zero, and an empty string, list or dict are false.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether Python treats it as true.</returns>
    public static bool IsTrue(object? value) => value switch
    {
        null => false,
        bool flag => flag,
        BigInteger number => !number.IsZero,
        double number => number != 0,
        _ => !IsEmptyOrZero(value),
    };

    private static string ReprOfObject(object value) => value switch
    {
        PythonDecimal number => "Decimal(" + PythonStrings.Repr(number.ToString()) + ")",
        string text => PythonStrings.Repr(text),
        PythonDict dictionary => ReprOrderedDict(dictionary),
        _ => "[" + string.Join(", ", ((IEnumerable<object?>)value).Select(Repr)) + "]",
    };

    private static bool IsEmptyOrZero(object value) => value switch
    {
        PythonDecimal number => number.Coefficient.Trim('0').Length == 0,
        string text => text.Length == 0,
        PythonDict dictionary => dictionary.Count == 0,
        _ => ((IReadOnlyCollection<object?>)value).Count == 0,
    };

    private static string ReprOrderedDict(PythonDict dictionary) =>
        dictionary.Count == 0
            ? "OrderedDict()"
            : "OrderedDict({" + string.Join(", ", dictionary.Keys.Cast<string>().Select(key => PythonStrings.Repr(key) + ": " + Repr(dictionary.Get(key)))) + "})";
}
