using System.Globalization;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Csvlook;

/// <summary>agate 1.14.2's column naming helpers (<c>agate/utils.py</c>): <c>letter_name</c> and <c>deduplicate</c>.</summary>
internal static class AgateColumnNames
{
    /// <summary>
    /// Ports <c>letter_name</c> (utils.py lines 210-219): the index's letter, repeated once more for each
    /// pass through the alphabet (<c>a</c>, ..., <c>z</c>, <c>aa</c>, <c>bb</c>, ...).
    /// </summary>
    /// <param name="index">The 0-based column index.</param>
    /// <returns>The name.</returns>
    public static string LetterName(int index) => new((char)('a' + (index % 26)), (index / 26) + 1);

    /// <summary>
    /// Ports <c>deduplicate(values, column_names=True)</c> (utils.py lines 253-291): an empty name (Python
    /// false: <c>None</c>, <c>''</c> or <c>0.0</c>) becomes its letter name with an <c>UnnamedColumnWarning</c>; a
    /// name already taken gets <c>_2</c>, <c>_3</c>, ... with a <c>DuplicateColumnWarning</c>.
    /// </summary>
    /// <param name="values">The header row's fields: strings, or floats a <c>-u 2</c> reader returns.</param>
    /// <param name="warn">Receives each warning.</param>
    /// <returns>The names.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a name that is a non-zero float.</exception>
    public static IReadOnlyList<string> Deduplicate(IReadOnlyList<object?> values, Action<PythonWarning> warn)
    {
        List<string> finalValues = [];
        for (int i = 0; i < values.Count; i++)
        {
            string newValue = NameOf(values[i], i, warn);
            string finalValue = newValue;
            int duplicates = 0;
            while (finalValues.Contains(finalValue))
            {
                finalValue = newValue + "_" + (duplicates + 2).ToString(CultureInfo.InvariantCulture);
                duplicates++;
            }

            if (duplicates > 0)
            {
                warn(new PythonWarning("agate/utils.py", 288, "DuplicateColumnWarning", $"Column name \"{newValue}\" already exists in Table. Column will be renamed to \"{finalValue}\".", "warn_duplicate_column(new_value, final_value)"));
            }

            finalValues.Add(finalValue);
        }

        return finalValues;
    }

    /// <summary>Python's <c>not value</c> for a header field, which is a string, a float or <c>None</c>: empty, zero or <c>None</c>.</summary>
    private static bool IsPythonFalse(object? value) => value switch
    {
        string text => text.Length == 0,
        double number => number == 0,
        _ => true,
    };

    private static string NameOf(object? value, int index, Action<PythonWarning> warn)
    {
        if (IsPythonFalse(value))
        {
            string letterName = LetterName(index);
            warn(new PythonWarning("agate/utils.py", 272, "UnnamedColumnWarning", $"Column {index} has no name. Using \"{letterName}\".", "warn_unnamed_column(i, new_value)"));
            return letterName;
        }

        return value as string ?? throw new PythonException("ValueError", "Column names must be strings or None.");
    }
}
