using Snip.Csvkit.Sql.Ast;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// <c>CREATE [TEMP|TEMPORARY] TABLE ...</c> and <c>CREATE [UNIQUE] INDEX ...</c>. Every other CREATE (VIEW, TRIGGER,
/// VIRTUAL TABLE, a TEMP INDEX) is outside the subset: SQLite's syntax error at the keyword after CREATE or TEMP.
/// </summary>
internal static class SqlCreateParser
{
    /// <summary>Parses the CREATE statement at the cursor's <c>CREATE</c>.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The statement.</returns>
    internal static SqlStatement Parse(SqlStatementParser parser)
    {
        parser.Cursor.ExpectKeyword("CREATE");
        if (parser.Cursor.TryTakeKeyword("TEMP") || parser.Cursor.TryTakeKeyword("TEMPORARY"))
        {
            parser.Cursor.ExpectKeyword("TABLE");
            return SqlCreateTableParser.Parse(parser, true);
        }

        if (parser.Cursor.TryTakeKeyword("TABLE"))
        {
            return SqlCreateTableParser.Parse(parser, false);
        }

        bool isUnique = parser.Cursor.TryTakeKeyword("UNIQUE");
        parser.Cursor.ExpectKeyword("INDEX");
        return SqlCreateIndexParser.Parse(parser, isUnique);
    }

    /// <summary>Takes an optional <c>IF NOT EXISTS</c>; <c>IF</c> alone is a syntax error at the token after it (observed).</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>Whether it was there.</returns>
    internal static bool TakeIfNotExists(SqlStatementParser parser)
    {
        if (!parser.Cursor.TryTakeKeyword("IF"))
        {
            return false;
        }

        parser.Cursor.ExpectKeyword("NOT");
        parser.Cursor.ExpectKeyword("EXISTS");
        return true;
    }
}
