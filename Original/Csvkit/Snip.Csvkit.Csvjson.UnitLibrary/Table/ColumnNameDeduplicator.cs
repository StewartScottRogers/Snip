using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Csvjson.Table;

/// <summary>agate 1.14.2's <c>utils.deduplicate(values, column_names=True)</c> (agate/utils.py lines 253-292).</summary>
internal static class ColumnNameDeduplicator
{
    /// <summary>
    /// The header row's names made unique: a false name (empty, <c>None</c>, <c>0.0</c>) becomes its column's
    /// letter name with an <c>UnnamedColumnWarning</c>, and a repeated name gets <c>_2</c>, <c>_3</c> and so on with
    /// a <c>DuplicateColumnWarning</c>.
    /// </summary>
    /// <param name="names">The header row's cells: strings, or the floats and <c>None</c> a non-default quoting reads.</param>
    /// <param name="warn">Receives each warning.</param>
    /// <returns>The names.</returns>
    /// <exception cref="PythonException"><c>ValueError: Column names must be strings or None.</c> for a non-zero float.</exception>
    public static IReadOnlyList<string> Deduplicate(IReadOnlyList<object?> names, Action<AgateWarning> warn)
    {
        List<string> finalValues = [];
        for (int index = 0; index < names.Count; index++)
        {
            string newValue = NameAt(names[index], index, warn);
            string finalValue = newValue;
            int duplicates = 0;
            while (finalValues.Contains(finalValue, StringComparer.Ordinal))
            {
                finalValue = newValue + "_" + (duplicates + 2).ToString(CultureInfo.InvariantCulture);
                duplicates++;
            }

            if (duplicates > 0)
            {
                warn(AgateWarning.DuplicateColumn(newValue, finalValue));
            }

            finalValues.Add(finalValue);
        }

        return finalValues;
    }

    private static string NameAt(object? value, int index, Action<AgateWarning> warn)
    {
        if (value is string text && text.Length > 0)
        {
            return text;
        }

        if (value is double number && number != 0)
        {
            throw new PythonException("ValueError", "Column names must be strings or None.");
        }

        // What is left is falsy: '' or None (a header cell is only ever a str, a float or None) or 0.0.
        string letterName = DefaultHeaders.LetterName(index);
        warn(AgateWarning.UnnamedColumn(index, letterName));
        return letterName;
    }
}
