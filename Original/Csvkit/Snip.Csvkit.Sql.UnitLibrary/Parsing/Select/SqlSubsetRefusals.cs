using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Select;

/// <summary>
/// The SELECT syntax outside this engine's subset (ADR-0153): window functions (<c>OVER</c>), the <c>WINDOW</c> clause,
/// <c>WITH RECURSIVE</c> and the <c>INDEXED BY</c> hint. Each is refused with SQLite's own syntax error at its keyword,
/// <c>near "&lt;keyword as written&gt;": syntax error</c>, never parsed and then ignored.
/// </summary>
internal static class SqlSubsetRefusals
{
    /// <summary>SQLite's syntax error at <paramref name="token"/>, for a keyword already taken from the cursor.</summary>
    /// <param name="token">The refused keyword.</param>
    /// <returns>The exception, for the caller to throw.</returns>
    internal static SqlException At(SqlToken token) => new($"near \"{token.Text}\": syntax error");

    /// <summary>
    /// True when the cursor is at a window function's <c>OVER</c>. SQLite takes <c>OVER</c> as that keyword only right
    /// after a <c>)</c> and before <c>(</c> or a window's name; anywhere else it is a name, so <c>SELECT 1 over</c> and
    /// <c>SELECT count(*) over</c> name their column <c>over</c> (observed).
    /// </summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>Whether it is.</returns>
    internal static bool IsWindowOver(SqlTokenCursor cursor) =>
        cursor.IsKeyword("OVER")
        && cursor.PreviousEnd > 0
        && cursor.Slice(cursor.PreviousEnd - 1, cursor.PreviousEnd) == ")"
        && (SqlTokenCursor.IsSymbol(cursor.Peek(1), "(") || SqlNameKeywords.IsName(cursor.Peek(1)));

    /// <summary>
    /// True when the cursor is at a <c>WINDOW name AS</c> clause. SQLite takes <c>WINDOW</c> as that keyword only before a
    /// name and <c>AS</c>; anywhere else it is a name, so <c>FROM t window</c> aliases <c>t</c> (observed).
    /// </summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>Whether it is.</returns>
    internal static bool IsWindowClause(SqlTokenCursor cursor)
    {
        if (!cursor.IsKeyword("WINDOW") || !SqlNameKeywords.IsName(cursor.Peek(1)))
        {
            return false;
        }

        SqlToken afterName = cursor.Peek(2);
        return afterName.Kind == SqlTokenKind.Keyword && afterName.Value == "AS";
    }
}
