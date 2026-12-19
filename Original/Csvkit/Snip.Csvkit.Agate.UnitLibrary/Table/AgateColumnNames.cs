using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Table;

/// <summary>agate 1.14.2's column naming (<c>agate/utils.py</c>): <c>letter_name</c> and <c>deduplicate</c>.</summary>
public static class AgateColumnNames
{
    /// <summary>
    /// Ports <c>letter_name</c> (utils.py lines 210-219): the index's letter, repeated once more for each pass
    /// through the alphabet (<c>a</c>, ..., <c>z</c>, <c>aa</c>, <c>bb</c>, ...).
    /// </summary>
    /// <param name="index">The zero-based column index.</param>
    /// <returns>The name.</returns>
    public static string LetterName(int index) => new((char)('a' + (index % 26)), (index / 26) + 1);

    /// <summary>
    /// Ports <c>deduplicate(values, column_names=True)</c> (utils.py lines 253-292): a false name (Python's
    /// <c>not value</c>) becomes its letter name with an <c>UnnamedColumnWarning</c>; a name already taken gets
    /// <c>_2</c>, <c>_3</c>, ... with a <c>DuplicateColumnWarning</c>.
    /// </summary>
    /// <param name="values">The names as read: strings, or the floats, numbers and None a reader or a file format gives.</param>
    /// <param name="warnings">Where agate's warnings go.</param>
    /// <returns>The names.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a true name that is not a string.</exception>
    public static IReadOnlyList<string> Deduplicate(IReadOnlyList<object?> values, AgateWarnings warnings)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(warnings);
        List<string> finalValues = [];
        for (int index = 0; index < values.Count; index++)
        {
            string newValue = NameOf(values[index], index, warnings);
            string finalValue = newValue;
            int duplicates = 0;
            while (finalValues.Contains(finalValue, StringComparer.Ordinal))
            {
                finalValue = newValue + "_" + (duplicates + 2).ToString(CultureInfo.InvariantCulture);
                duplicates++;
            }

            if (duplicates > 0)
            {
                warnings.Warn(AgateWarningSite.DuplicateColumn, "DuplicateColumnWarning", $"Column name \"{newValue}\" already exists in Table. Column will be renamed to \"{finalValue}\".");
            }

            finalValues.Add(finalValue);
        }

        return finalValues;
    }

    /// <summary><c>str(tuple(names))</c>: <c>()</c>, <c>('a',)</c> or <c>('a', 'b')</c>.</summary>
    /// <param name="names">The names.</param>
    /// <returns>Python's text for the tuple.</returns>
    public static string TupleStr(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        return "(" + string.Join(", ", names.Select(PythonText.Repr)) + (names.Count == 1 ? ",)" : ")");
    }

    /// <summary>Python's truth value of a name: None, False, an empty string and a zero number are false.</summary>
    /// <param name="value">The name as read.</param>
    /// <returns>Whether <c>bool(value)</c> is true.</returns>
    public static bool IsTrue(object? value) => value switch
    {
        null => false,
        string text => text.Length > 0,
        bool flag => flag,
        _ => !IsZero(value),
    };

    /// <summary>Whether <paramref name="value"/> is a number equal to zero: a float, an int or a finite <c>Decimal</c>.</summary>
    private static bool IsZero(object value) => value switch
    {
        double number => number == 0,
        BigInteger number => number.IsZero,
        PythonDecimal number => number.Kind == PythonDecimalKind.Finite && number.Coefficient.Trim('0').Length == 0,
        _ => false,
    };

    /// <summary>Lines 269-276: <c>if not value</c> takes the letter name; a string is kept; anything else raises.</summary>
    private static string NameOf(object? value, int index, AgateWarnings warnings)
    {
        if (!IsTrue(value))
        {
            string letterName = LetterName(index);
            warnings.Warn(AgateWarningSite.UnnamedColumn, "UnnamedColumnWarning", string.Create(CultureInfo.InvariantCulture, $"Column {index} has no name. Using \"{letterName}\"."));
            return letterName;
        }

        return value as string ?? throw new PythonException("ValueError", "Column names must be strings or None.");
    }
}
