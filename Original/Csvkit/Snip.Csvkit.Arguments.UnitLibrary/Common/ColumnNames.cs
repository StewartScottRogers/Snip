using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.Common;

/// <summary>
/// A csvkit tool's column names: the header row agate's reader returned (a Python list), or the
/// default headers <c>make_default_headers</c> made (a Python tuple). Which one shows in the
/// <c>repr</c> a <see cref="ColumnIdentifierException"/> message quotes.
/// </summary>
/// <param name="names">The names: strings, or the floats and None a non-numeric quoting reads.</param>
/// <param name="isTuple">Whether Python holds the names in a tuple rather than a list.</param>
public sealed class ColumnNames(IReadOnlyList<object?> names, bool isTuple)
{
    /// <summary>Gets the names.</summary>
    public IReadOnlyList<object?> Names { get; } = names ?? throw new ArgumentNullException(nameof(names));

    /// <summary>Gets a value indicating whether Python holds the names in a tuple rather than a list.</summary>
    public bool IsTuple { get; } = isTuple;

    /// <summary>Gets the number of names.</summary>
    public int Count => Names.Count;

    /// <summary><c>column_names.index(name)</c> for a string: the first position holding it, or -1.</summary>
    /// <param name="name">The name to find.</param>
    /// <returns>The position, or -1 when no name equals it.</returns>
    public int IndexOf(string name)
    {
        for (int index = 0; index < Names.Count; index++)
        {
            if (Names[index] is string text && string.Equals(text, name, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary><c>str(name)</c> of the name at <paramref name="index"/>.</summary>
    /// <param name="index">The position.</param>
    /// <returns>Python's text for the name.</returns>
    public string StrAt(int index) => Names[index] switch
    {
        null => "None",
        string text => text,
        object other => PythonText.Str(other),
    };

    /// <summary><c>repr(column_names)[1:-1]</c>: each name's <c>repr</c> joined by <c>, </c>, with the trailing comma of a one-name tuple.</summary>
    /// <returns>The text between the brackets.</returns>
    public string ReprWithoutBrackets()
    {
        string joined = string.Join(", ", Names.Select(Repr));
        return IsTuple && Names.Count == 1 ? joined + "," : joined;
    }

    private static string Repr(object? name) => name switch
    {
        null => "None",
        string text => PythonText.Repr(text),
        object other => PythonText.Str(other),
    };
}
