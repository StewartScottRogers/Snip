using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.Common;

/// <summary>
/// csvkit 2.2.0's <c>match_column_identifier</c> and <c>parse_column_identifiers</c> (<c>csvkit/cli.py</c>
/// lines 487-579): column names, column numbers counted from the offset, and ranges <c>a-b</c> or <c>a:b</c>.
/// </summary>
public static class ColumnIdentifiers
{
    private const string InvalidRange = "Invalid range %s. Ranges must be two integers separated by a - or : character.";

    /// <summary>
    /// <c>match_column_identifier(column_names, c, column_offset)</c> for a string: a name that is not all
    /// digits and is a column name gives its position; anything else is read as a column number.
    /// </summary>
    /// <param name="columnNames">The column names.</param>
    /// <param name="identifier">The name or number.</param>
    /// <param name="columnOffset">The number of the first column: 1, 0 with <c>--zero</c>, one less with line numbers.</param>
    /// <returns>The zero-based column position.</returns>
    /// <exception cref="ColumnIdentifierException">The identifier is neither a name nor a number, or the number is out of range.</exception>
    public static int Match(ColumnNames columnNames, string identifier, int columnOffset)
    {
        ArgumentNullException.ThrowIfNull(columnNames);
        ArgumentNullException.ThrowIfNull(identifier);
        int position = IsPythonDigit(identifier) ? -1 : columnNames.IndexOf(identifier);
        if (position >= 0)
        {
            return position;
        }

        return PythonText.TryParseInt(identifier, out BigInteger number)
            ? Match(columnNames, number, columnOffset)
            : throw new ColumnIdentifierException(
                $"Column '{identifier}' is invalid. It is neither an integer nor a column name. Column names are: {columnNames.ReprWithoutBrackets()}");
    }

    /// <summary><c>match_column_identifier(column_names, c, column_offset)</c> for an integer: always a column number.</summary>
    /// <param name="columnNames">The column names.</param>
    /// <param name="number">The column number.</param>
    /// <param name="columnOffset">The number of the first column.</param>
    /// <returns>The zero-based column position.</returns>
    /// <exception cref="ColumnIdentifierException">The number is before the first column or after the last.</exception>
    /// <exception cref="Agate.Csv.PythonException">There are no columns and the number is past them (<c>IndexError</c>).</exception>
    public static int Match(ColumnNames columnNames, BigInteger number, int columnOffset)
    {
        ArgumentNullException.ThrowIfNull(columnNames);
        BigInteger position = number - columnOffset;
        if (position < 0)
        {
            throw new ColumnIdentifierException($"Column {Format(number)} is invalid. Columns are 1-based.");
        }

        if (position >= columnNames.Count)
        {
            throw new ColumnIdentifierException(
                $"Column {Format(number)} is invalid. The last column is '{LastName(columnNames)}' at index {Format(columnNames.Count - 1 + columnOffset)}.");
        }

        return (int)position;
    }

    /// <summary>
    /// <c>parse_column_identifiers(ids, column_names, column_offset, excluded_columns)</c>: the positions
    /// <paramref name="identifiers"/> selects (every column when it is empty), less those
    /// <paramref name="excludedIdentifiers"/> (<c>-C</c>) names. An excluded identifier that is neither a
    /// column nor a range is ignored, and an excluded range open at its end stops before the last column.
    /// </summary>
    /// <param name="identifiers">The comma-separated <c>-c</c> identifiers, or <see langword="null"/>.</param>
    /// <param name="columnNames">The column names.</param>
    /// <param name="columnOffset">The number of the first column.</param>
    /// <param name="excludedIdentifiers">The comma-separated <c>-C</c> identifiers, or <see langword="null"/>.</param>
    /// <returns>The selected zero-based positions, in order, repeats kept.</returns>
    /// <exception cref="ColumnIdentifierException">An identifier or range is invalid.</exception>
    public static IReadOnlyList<int> Parse(string? identifiers, ColumnNames columnNames, int columnOffset = 1, string? excludedIdentifiers = null)
    {
        ArgumentNullException.ThrowIfNull(columnNames);
        if (columnNames.Count == 0)
        {
            return [];
        }

        List<int> columns = string.IsNullOrEmpty(identifiers)
            ? [.. Enumerable.Range(0, columnNames.Count)]
            : ParseList(identifiers, columnNames, columnOffset, excluding: false);
        if (string.IsNullOrEmpty(excludedIdentifiers))
        {
            return columns;
        }

        List<int> excludes = ParseList(excludedIdentifiers, columnNames, columnOffset, excluding: true);
        return [.. columns.Where(column => !excludes.Contains(column))];
    }

    private static List<int> ParseList(string identifiers, ColumnNames columnNames, int columnOffset, bool excluding)
    {
        List<int> columns = [];
        foreach (string identifier in identifiers.Split(','))
        {
            try
            {
                columns.Add(Match(columnNames, identifier, columnOffset));
            }
            catch (ColumnIdentifierException) when (TrySplitRange(identifier, out string start, out string end))
            {
                AddRange(columns, columnNames, columnOffset, RangeStart(start), RangeEnd(end, columnNames.Count + (excluding ? 0 : 1)));
            }
            catch (ColumnIdentifierException) when (excluding)
            {
                // parse_column_identifiers ignores an excluded identifier that is neither a column nor a range.
            }
        }

        return columns;
    }

    private static void AddRange(List<int> columns, ColumnNames columnNames, int columnOffset, BigInteger start, BigInteger end)
    {
        for (BigInteger number = start; number < end; number++)
        {
            columns.Add(Match(columnNames, number, columnOffset));
        }
    }

    private static bool TrySplitRange(string identifier, out string start, out string end)
    {
        int separator = identifier.IndexOf(':', StringComparison.Ordinal);
        if (separator < 0)
        {
            separator = identifier.IndexOf('-', StringComparison.Ordinal);
        }

        start = separator < 0 ? string.Empty : identifier[..separator];
        end = separator < 0 ? string.Empty : identifier[(separator + 1)..];
        return separator >= 0;
    }

    private static BigInteger RangeStart(string start) =>
        start.Length == 0 ? BigInteger.One : ParseRangeEnd(start);

    private static BigInteger RangeEnd(string end, BigInteger openEnd) =>
        end.Length == 0 ? openEnd : ParseRangeEnd(end) + 1;

    private static BigInteger ParseRangeEnd(string text) =>
        PythonText.TryParseInt(text, out BigInteger value) ? value : throw new ColumnIdentifierException(InvalidRange);

    private static string LastName(ColumnNames columnNames) => columnNames.Count > 0
        ? columnNames.StrAt(columnNames.Count - 1)
        : throw new Agate.Csv.PythonException("IndexError", columnNames.IsTuple ? "tuple index out of range" : "list index out of range");

    private static string Format(BigInteger number) => number.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Python's <c>str.isdigit</c>: not empty, and every character a decimal digit or a digit-valued
    /// other number (superscripts, circled digits).
    /// </summary>
    private static bool IsPythonDigit(string text) => text.Length > 0 && text.EnumerateRunes().All(IsDigitRune);

    private static bool IsDigitRune(Rune rune) => Rune.GetUnicodeCategory(rune) switch
    {
        UnicodeCategory.DecimalDigitNumber => true,
        UnicodeCategory.OtherNumber => IsDigitValue(Rune.GetNumericValue(rune)),
        _ => false,
    };

    /// <summary>Whether an other number's numeric value is a single digit (never negative for that category).</summary>
    private static bool IsDigitValue(double value) => value <= 9 && value == Math.Floor(value);
}
