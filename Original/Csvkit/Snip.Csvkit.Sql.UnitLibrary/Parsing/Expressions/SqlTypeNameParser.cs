using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// Parses type names (sqlite.org <c>syntax/type-name.html</c>) and the names after <c>COLLATE</c>, both of which may be
/// written as names or as 'string' literals (observed: <c>CAST('1' AS 'integer')</c> and <c>'a' COLLATE 'nocase'</c>
/// are accepted by the pinned sqlite3 3.50.4 shell).
/// </summary>
internal static class SqlTypeNameParser
{
    /// <summary>
    /// Parses zero or more names, then, after at least one, an optional <c>(n)</c> or <c>(n, m)</c> of signed numbers.
    /// </summary>
    /// <param name="cursor">The cursor.</param>
    /// <param name="endingKeywords">Keywords that end the type name although they could stand as a name.</param>
    /// <returns>The type name as written, or empty when the cursor is not at one.</returns>
    internal static string Parse(SqlTokenCursor cursor, IReadOnlySet<string> endingKeywords)
    {
        ArgumentNullException.ThrowIfNull(endingKeywords);
        if (!IsTypeWord(cursor.Current, endingKeywords))
        {
            return string.Empty;
        }

        int start = cursor.Current.Offset;
        while (IsTypeWord(cursor.Current, endingKeywords))
        {
            cursor.Advance();
        }

        if (cursor.TryTakeSymbol("("))
        {
            TakeSignedNumber(cursor);
            if (cursor.TryTakeSymbol(","))
            {
                TakeSignedNumber(cursor);
            }

            cursor.ExpectSymbol(")");
        }

        return cursor.Slice(start, cursor.PreviousEnd);
    }

    /// <summary>Takes a name or a 'string' literal standing as one, such as a collating sequence's name.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The name, without quotes.</returns>
    /// <exception cref="SqlException">The current token is neither: SQLite's syntax error at it.</exception>
    internal static string TakeNameOrString(SqlTokenCursor cursor) =>
        cursor.Current.Kind == SqlTokenKind.String ? cursor.Advance().Value : cursor.TakeName();

    private static bool IsTypeWord(SqlToken token, IReadOnlySet<string> endingKeywords) =>
        token.Kind == SqlTokenKind.String
        || (SqlNameKeywords.IsName(token) && !(token.Kind == SqlTokenKind.Keyword && endingKeywords.Contains(token.Value)));

    /// <summary>Takes <c>[+|-] number</c>, the number an integer, real or hexadecimal literal.</summary>
    private static void TakeSignedNumber(SqlTokenCursor cursor)
    {
        if (!cursor.TryTakeSymbol("+"))
        {
            cursor.TryTakeSymbol("-");
        }

        if (cursor.Current.Kind is not (SqlTokenKind.Integer or SqlTokenKind.Real or SqlTokenKind.HexInteger))
        {
            throw cursor.SyntaxError();
        }

        cursor.Advance();
    }
}
