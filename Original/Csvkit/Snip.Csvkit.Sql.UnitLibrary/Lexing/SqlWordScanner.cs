namespace Snip.Csvkit.Sql.Lexing;

/// <summary>Scans a bare name: a keyword when it is on SQLite's list, otherwise an identifier (<c>lang_keywords.html</c>).</summary>
internal static class SqlWordScanner
{
    /// <summary>Scans the bare name starting at <paramref name="start"/>.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="start">The index of the name's first character, which <see cref="SqlCharacters.IsIdentifierStart"/> accepts.</param>
    /// <returns>A keyword, valued in upper case, or an identifier, valued as written.</returns>
    internal static SqlScan Scan(string sql, int start)
    {
        int end = SqlCharacters.SkipWhile(sql, start + 1, SqlCharacters.IsIdentifierPart);
        string word = sql[start..end];
        return SqlKeywords.IsKeyword(word)
            ? SqlScan.Recognized(SqlTokenKind.Keyword, end, word.ToUpperInvariant())
            : SqlScan.Recognized(SqlTokenKind.Identifier, end, word);
    }
}
