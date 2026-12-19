using System.Text;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// What <c>trim</c>, <c>ltrim</c> and <c>rtrim</c> share (<c>lang_corefunc.html</c>): the characters of Y (spaces when Y is
/// omitted) are removed from one or both ends of X. Observed, sqlite3 3.50.4: NULL when X or Y is NULL; numbers and BLOBs
/// are read as text, and the result is TEXT.
/// </summary>
internal static class SqlTrimming
{
    private static readonly Rune[] Spaces = [new(' ')];

    /// <summary>Trims the ends asked for.</summary>
    internal static SqlValue Trim(IReadOnlyList<SqlValue> arguments, bool fromStart, bool fromEnd)
    {
        if (SqlScalarArguments.AnyNull(arguments))
        {
            return SqlValue.Null;
        }

        Rune[] characters = SqlScalarArguments.Characters(SqlScalarArguments.ToText(arguments[0]));
        Rune[] removed = arguments.Count == 2 ? SqlScalarArguments.Characters(SqlScalarArguments.ToText(arguments[1])) : Spaces;
        IEnumerable<Rune> kept = fromStart ? characters.SkipWhile(removed.Contains) : characters;
        kept = fromEnd ? kept.Reverse().SkipWhile(removed.Contains).Reverse() : kept;
        return SqlValue.FromText(SqlScalarArguments.Join(kept));
    }
}
