using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Select;

/// <summary>
/// Parses the optional alias after a result column or a FROM source: <c>AS name</c>, or the name alone. After <c>AS</c>
/// any name or string will do (<c>AS left</c>, <c>AS 'x'</c>). Without <c>AS</c> an identifier, a string or a keyword
/// usable as a name will do, except the join keywords (<c>CROSS FULL INNER LEFT NATURAL OUTER RIGHT</c>), which start
/// a join, and <c>INDEXED</c>, which starts <c>INDEXED BY</c> (observed: each of the 89 name keywords tried as
/// <c>SELECT 1 kw</c>, <c>SELECT 1 FROM t kw</c> and with <c>AS</c>); nor <c>OVER</c> or <c>WINDOW</c> where they are
/// keywords (<see cref="SqlSubsetRefusals"/>).
/// </summary>
internal static class SqlAliasParser
{
    private static readonly HashSet<string> NotImplicitAliases = new(StringComparer.Ordinal)
    {
        "CROSS", "FULL", "INNER", "LEFT", "NATURAL", "OUTER", "RIGHT", "INDEXED",
    };

    /// <summary>Takes an alias when one is at the cursor.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The alias, without quotes, or null when there is none.</returns>
    /// <exception cref="SqlException"><c>AS</c> is not followed by a name: SQLite's syntax error.</exception>
    internal static string? TryParse(SqlTokenCursor cursor)
    {
        if (cursor.TryTakeKeyword("AS"))
        {
            return SqlTypeNameParser.TakeNameOrString(cursor);
        }

        return IsImplicitAlias(cursor) ? SqlTypeNameParser.TakeNameOrString(cursor) : null;
    }

    private static bool IsImplicitAlias(SqlTokenCursor cursor)
    {
        SqlToken token = cursor.Current;
        return token.Kind switch
        {
            SqlTokenKind.String or SqlTokenKind.Identifier => true,
            SqlTokenKind.Keyword => SqlNameKeywords.IsName(token)
                && !NotImplicitAliases.Contains(token.Value)
                && !SqlSubsetRefusals.IsWindowOver(cursor)
                && !SqlSubsetRefusals.IsWindowClause(cursor),
            _ => false,
        };
    }
}
