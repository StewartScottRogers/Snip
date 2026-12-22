using System.Globalization;
using System.Text;

namespace Snip.Csvkit.Sql.Errors;

/// <summary>
/// A statement's parameters as SQLAlchemy 2.1.10's error text shows them (<c>sqlalchemy/sql/util.py</c>,
/// <c>_repr_params</c> with 10 batches): long lists, and values of more than 300 characters, are shortened in the middle.
/// Each value is given as Python's <c>repr()</c> of it.
/// </summary>
public sealed class SqlStatementParameters
{
    private const int MaximumSets = 10;

    private const int MaximumValues = 100;

    private const int MaximumCharacters = 300;

    private SqlStatementParameters(string? text)
    {
        Text = text;
    }

    /// <summary>No parameters: the error has no parameters line.</summary>
    public static SqlStatementParameters None { get; } = new(null);

    /// <summary>The text after <c>[parameters: </c>, or null for none.</summary>
    internal string? Text { get; }

    /// <summary>
    /// The rows of values a statement was run with: one as <c>(1, 'a')</c>; several, an <c>executemany</c>, as a list, of
    /// which more than ten show the first eight and the last two (<c>_repr_params.__repr__</c>, <c>_repr_multi</c>).
    /// </summary>
    /// <param name="rows">Each row's values, as Python's <c>repr()</c>; at least one row.</param>
    /// <returns>The parameters.</returns>
    public static SqlStatementParameters OfRows(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentOutOfRangeException.ThrowIfZero(rows.Count);
        if (rows.Count == 1)
        {
            return new SqlStatementParameters(TupleOf(rows[0]));
        }

        if (rows.Count <= MaximumSets)
        {
            return new SqlStatementParameters($"[{TuplesOf(rows)}]");
        }

        string first = TuplesOf(rows.Take(MaximumSets - 2));
        string last = TuplesOf(rows.TakeLast(2));
        return new SqlStatementParameters(string.Create(
            CultureInfo.InvariantCulture,
            $"[{first}  ... displaying {MaximumSets} of {rows.Count} total bound parameter sets ...  {last}]"));
    }

    /// <summary>
    /// The list of rows an execution was given, before any was converted: SQLAlchemy shows it as one list of values, each
    /// row a <c>dict</c> shortened like a value (<c>_repr_param_list</c>).
    /// </summary>
    /// <param name="rows">Each row's <c>dict</c>, as Python's <c>repr()</c>.</param>
    /// <returns>The parameters.</returns>
    public static SqlStatementParameters OfUnconvertedRows(IReadOnlyList<string> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return new SqlStatementParameters($"[{ValuesOf(rows)}]");
    }

    private static string TuplesOf(IEnumerable<IReadOnlyList<string>> rows) => string.Join(", ", rows.Select(TupleOf));

    /// <summary>Ports <c>_repr_param_tuple</c>: a lone value has a comma after it.</summary>
    private static string TupleOf(IReadOnlyList<string> values) => $"({ValuesOf(values)}{(values.Count == 1 ? "," : string.Empty)})";

    /// <summary>Ports <c>_get_batches</c>: of more than 100 values, the first 50 and the last 50.</summary>
    private static string ValuesOf(IReadOnlyList<string> values)
    {
        if (values.Count <= MaximumValues)
        {
            return Joined(values);
        }

        string first = Joined(values.Take(MaximumValues / 2));
        string last = Joined(values.TakeLast(MaximumValues / 2));
        return string.Create(CultureInfo.InvariantCulture, $"{first} ... {values.Count - MaximumValues} parameters truncated ... {last}");
    }

    private static string Joined(IEnumerable<string> values) => string.Join(", ", values.Select(Shortened));

    /// <summary>Ports <c>_repr_base.trunc</c>: of more than 300 characters, counted as Python counts them, the first and last 150.</summary>
    private static string Shortened(string value)
    {
        Rune[] characters = [.. value.EnumerateRunes()];
        if (characters.Length <= MaximumCharacters)
        {
            return value;
        }

        string first = string.Concat(characters.Take(MaximumCharacters / 2));
        string last = string.Concat(characters.TakeLast(MaximumCharacters / 2));
        return string.Create(CultureInfo.InvariantCulture, $"{first} ... ({characters.Length - MaximumCharacters} characters truncated) ... {last}");
    }
}
