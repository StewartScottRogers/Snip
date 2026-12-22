using System.Text;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Functions.Numeric;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// How the text and general scalar functions read their arguments (<c>lang_corefunc.html</c>): a value as TEXT the way
/// CAST does (a number as SQLite prints it, a BLOB's bytes as UTF-8), as an INTEGER the way <c>sqlite3_value_int64</c>
/// does (NULL is 0, a REAL truncated, TEXT and BLOB by integer prefix), and text as its characters (code points).
/// </summary>
internal static class SqlScalarArguments
{
    /// <summary>The longest TEXT or BLOB a function may make: SQLite's default <c>SQLITE_MAX_LENGTH</c>, a billion bytes.</summary>
    internal const int LengthLimit = 1_000_000_000;

    /// <summary>A non-NULL value's text.</summary>
    internal static string ToText(SqlValue value) => SqlCast.ToText(value).Text;

    /// <summary>A value as an INTEGER; NULL is 0.</summary>
    internal static long ToInteger(SqlValue value) => value.IsNull ? 0 : SqlNumericArguments.ToInteger(value);

    /// <summary>The characters (Unicode code points) of <paramref name="text"/>.</summary>
    internal static Rune[] Characters(string text) => [.. text.EnumerateRunes()];

    /// <summary>Joins characters back into text.</summary>
    internal static string Join(IEnumerable<Rune> characters) => string.Concat(characters.Select(character => character.ToString()));

    /// <summary>True when any argument is NULL.</summary>
    internal static bool AnyNull(IReadOnlyList<SqlValue> arguments) => arguments.Any(argument => argument.IsNull);

    /// <summary>
    /// Throws SQLite's error for a call with fewer arguments than a function taking any number at least needs, such as
    /// <c>coalesce(1)</c>. The registry finds such a function for every count, so it checks the count itself; the name is
    /// the function's own, where SQLite echoes the name as written.
    /// </summary>
    /// <exception cref="SqlException"><c>wrong number of arguments to function name()</c>.</exception>
    internal static void RequireAtLeast(string name, IReadOnlyList<SqlValue> arguments, int minimum)
    {
        if (arguments.Count < minimum)
        {
            throw new SqlException($"wrong number of arguments to function {name}()");
        }
    }

    /// <summary>A length in bytes held to <see cref="LengthLimit"/>.</summary>
    /// <exception cref="SqlException"><c>string or blob too big</c> past the limit (observed, sqlite3 3.50.4).</exception>
    internal static int RequireLength(long length) =>
        length > LengthLimit ? throw new SqlException("string or blob too big", PythonSqliteErrorClass.DataError) : (int)Math.Max(length, 0);
}
