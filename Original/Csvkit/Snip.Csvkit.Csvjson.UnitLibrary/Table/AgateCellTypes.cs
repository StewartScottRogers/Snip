using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.Table;

/// <summary>
/// agate 1.14.2's <c>TypeTester.run</c> (agate/type_tester.py lines 76-131, with no <c>force</c> and no
/// <c>limit</c>, as csvkit builds it) and the casting loop of <c>Table.__init__</c> (agate/table/__init__.py lines
/// 119-140), over cells that are strings, <c>None</c>, or the floats CPython's reader gives unquoted fields under
/// <c>--quoting 2</c>. A float casts only to <c>Number</c> (<c>Decimal(repr(d))</c>) and <c>Text</c> (<c>str(d)</c>):
/// every other type's <c>cast</c> refuses a value that is neither a string nor <c>None</c>.
/// </summary>
internal static class AgateCellTypes
{
    /// <summary>Infers each column's type: the first of <paramref name="possibleTypes"/> every value in the column casts to.</summary>
    /// <param name="rows">The rows as read; a short row leaves its missing columns untested.</param>
    /// <param name="columnCount">The number of columns.</param>
    /// <param name="possibleTypes">The types to test, in order of preference, the last one <c>Text</c>.</param>
    /// <returns>One type per column.</returns>
    public static IReadOnlyList<AgateDataType> Infer(IReadOnlyList<IReadOnlyList<object?>> rows, int columnCount, IReadOnlyList<AgateDataType> possibleTypes)
    {
        List<HashSet<AgateDataType>> hypotheses = [.. Enumerable.Range(0, columnCount).Select(_ => new HashSet<AgateDataType>(possibleTypes, ReferenceEqualityComparer.Instance))];
        foreach (IReadOnlyList<object?> row in rows)
        {
            for (int index = 0; index < columnCount && index < row.Count; index++)
            {
                if (hypotheses[index].Count > 1)
                {
                    object? value = row[index];
                    hypotheses[index].RemoveWhere(columnType => !Accepts(columnType, value));
                }
            }
        }

        return [.. hypotheses.Select(hypothesis => possibleTypes.First(hypothesis.Contains))];
    }

    /// <summary><c>column_type.cast(value)</c>.</summary>
    /// <param name="columnType">The column's type.</param>
    /// <param name="value">The cell as read.</param>
    /// <returns>The cast value.</returns>
    public static object? Cast(AgateDataType columnType, object? value)
    {
        ArgumentNullException.ThrowIfNull(columnType);
        if (value is double number)
        {
            string repr = PythonFloat.Repr(number);
            return columnType is AgateNumber ? PythonDecimal.Parse(repr) : repr;
        }

        return columnType.Cast((string?)value);
    }

    private static bool Accepts(AgateDataType columnType, object? value) =>
        value is double ? columnType is AgateNumber or AgateText : columnType.Test((string?)value);
}
