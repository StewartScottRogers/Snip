using System.Globalization;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Csvsort;

/// <summary>agate 1.14.2's column naming: <c>utils.letter_name</c> and <c>utils.deduplicate</c> (<c>agate/utils.py</c> lines 210-292).</summary>
internal static class AgateColumnNames
{
    /// <summary><c>letter_name(index)</c>: <c>a</c> to <c>z</c>, then <c>aa</c> to <c>zz</c>, and so on.</summary>
    /// <param name="index">The zero-based column index.</param>
    /// <returns>The name.</returns>
    public static string LetterName(int index) => new((char)('a' + (index % 26)), (index / 26) + 1);

    /// <summary>
    /// <c>deduplicate(values, column_names=True)</c>: an empty or false name becomes its letter name with an
    /// <c>UnnamedColumnWarning</c>; a repeated name gets <c>_2</c>, <c>_3</c>, ... with a <c>DuplicateColumnWarning</c>.
    /// </summary>
    /// <param name="values">The header row: strings, or the floats a non-numeric quoting reads.</param>
    /// <param name="warn">Receives each warning's text.</param>
    /// <returns>The column names.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a name that is neither a string nor false.</exception>
    public static IReadOnlyList<string> Deduplicate(IReadOnlyList<object?> values, Action<string> warn)
    {
        List<string> finalValues = [];
        for (int index = 0; index < values.Count; index++)
        {
            string newValue = Name(values[index], index, warn);
            string finalValue = newValue;
            int duplicates = 0;
            while (finalValues.Contains(finalValue))
            {
                finalValue = newValue + "_" + (duplicates + 2).ToString(CultureInfo.InvariantCulture);
                duplicates++;
            }

            if (duplicates > 0)
            {
                warn(PythonWarning.DuplicateColumn.Format($"Column name \"{newValue}\" already exists in Table. Column will be renamed to \"{finalValue}\"."));
            }

            finalValues.Add(finalValue);
        }

        return finalValues;
    }

    /// <summary>Lines 269-276: <c>if not value</c> takes the letter name; a string is kept; anything else raises.</summary>
    private static string Name(object? value, int index, Action<string> warn)
    {
        if (IsFalse(value))
        {
            string letterName = LetterName(index);
            warn(PythonWarning.UnnamedColumn.Format(string.Create(CultureInfo.InvariantCulture, $"Column {index} has no name. Using \"{letterName}\".")));
            return letterName;
        }

        return value as string ?? throw new PythonException("ValueError", "Column names must be strings or None.");
    }

    /// <summary>Python's <c>not value</c> for a header cell: None, an empty string or a zero float.</summary>
    private static bool IsFalse(object? value) => value switch
    {
        null => true,
        string text => text.Length == 0,
        double number => number == 0,
        _ => false,
    };
}
