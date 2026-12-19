using Snip.Csvkit.Sql.Functions.Numeric;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar.Printf;

/// <summary>
/// The arguments a format's conversions take, in order. Observed, sqlite3 3.50.4: a missing argument reads as NULL, and
/// NULL is 0 to a number conversion (<c>printf('%d')</c> is <c>0</c>); a number conversion reads TEXT and BLOB by numeric
/// prefix (<c>printf('%d', '12abc')</c> is <c>12</c>) and a REAL as an integer truncated and held to 64 bits.
/// </summary>
/// <param name="values">The function's arguments.</param>
/// <param name="first">The index of the first argument after the format.</param>
internal sealed class SqlPrintfArguments(IReadOnlyList<SqlValue> values, int first)
{
    private int next = first;

    /// <summary>The next argument as an integer.</summary>
    internal long NextInteger() => SqlScalarArguments.ToInteger(Next());

    /// <summary>The next argument as a REAL.</summary>
    internal double NextReal()
    {
        SqlValue value = Next();
        return value.IsNull ? 0.0 : SqlNumericArguments.ToReal(value);
    }

    /// <summary>The next argument's text, or <see langword="null"/> for NULL.</summary>
    internal string? NextText()
    {
        SqlValue value = Next();
        return value.IsNull ? null : SqlScalarArguments.ToText(value);
    }

    private SqlValue Next() => next < values.Count ? values[next++] : SqlValue.Null;
}
