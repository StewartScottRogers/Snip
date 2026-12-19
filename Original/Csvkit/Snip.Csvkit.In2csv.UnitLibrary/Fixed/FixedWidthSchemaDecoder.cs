using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv.Fixed;

/// <summary>
/// csvkit 2.2.0's <c>SchemaDecoder</c> (<c>csvkit/convert/fixed.py</c> lines 139-184): finds the <c>column</c>,
/// <c>start</c> and <c>length</c> columns in the schema's header, then reads each row as a field, its starts
/// one-based when the first row's start is 1.
/// </summary>
internal sealed class FixedWidthSchemaDecoder
{
    private readonly int column;
    private readonly int start;
    private readonly int length;
    private bool? oneBased;

    /// <summary><c>SchemaDecoder.__init__</c> (lines 153-164): <c>header.index(p)</c> for each required column.</summary>
    /// <param name="header">The schema's header row.</param>
    /// <exception cref="PythonException"><c>ValueError: A column named "&lt;p&gt;" must exist in the schema file.</c></exception>
    public FixedWidthSchemaDecoder(IReadOnlyList<object?> header)
    {
        column = IndexOf(header, "column");
        start = IndexOf(header, "start");
        length = IndexOf(header, "length");
    }

    /// <summary><c>SchemaDecoder.__call__</c> (lines 166-184).</summary>
    /// <param name="row">A schema row.</param>
    /// <returns>The field.</returns>
    /// <exception cref="PythonException"><c>IndexError</c> for a short row, <c>ValueError</c> for a start or length that is not an integer.</exception>
    public FixedWidthField Decode(IReadOnlyList<object?> row)
    {
        oneBased ??= ParseInt(Item(row, start)) == BigInteger.One;
        BigInteger adjustedStart = ParseInt(Item(row, start)) - (oneBased.Value ? 1 : 0);
        return new FixedWidthField(Item(row, column), adjustedStart, ParseInt(Item(row, length)));
    }

    /// <summary>
    /// Python's <c>int(text)</c> in base 10: surrounding whitespace, a sign, then decimal digits (any Unicode
    /// decimal digit) with single underscores between them.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <returns>The integer.</returns>
    /// <exception cref="PythonException"><c>ValueError: invalid literal for int() with base 10: '&lt;text&gt;'</c>.</exception>
    public static BigInteger ParseInt(object? value)
    {
        string text = (string)value!;
        Match match = IntegerLiteral.Match(PythonStrip.Strip(text));
        if (!match.Success)
        {
            throw new PythonException("ValueError", $"invalid literal for int() with base 10: {PythonStrings.Repr(text)}");
        }

        string digits = string.Concat(match.Groups["digits"].Value.Where(char.IsDigit).Select(character => char.GetNumericValue(character).ToString(CultureInfo.InvariantCulture)));
        BigInteger magnitude = BigInteger.Parse(digits, CultureInfo.InvariantCulture);
        return match.Groups["sign"].Value == "-" ? -magnitude : magnitude;
    }

    private static readonly Regex IntegerLiteral = new(@"^(?<sign>[+-]?)(?<digits>\d(?:_?\d)*)\z", RegexOptions.CultureInvariant);

    private static int IndexOf(IReadOnlyList<object?> header, string name)
    {
        int index = header.ToList().IndexOf(name);
        return index >= 0 ? index : throw new PythonException("ValueError", $"A column named \"{name}\" must exist in the schema file.");
    }

    private static object? Item(IReadOnlyList<object?> row, int index) =>
        index < row.Count ? row[index] : throw new PythonException("IndexError", "list index out of range");
}
