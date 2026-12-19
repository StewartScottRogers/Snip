namespace Snip.Csvkit.Sql.Lexing;

/// <summary>
/// Scans operators (<c>lang_expr.html</c> section 2), punctuation and comments (<c>lang_comment.html</c>). Any other
/// character is one unrecognized token, as SQLite reports <c>unrecognized token: "!"</c> for a <c>!</c> without <c>=</c>.
/// </summary>
internal static class SqlSymbolScanner
{
    /// <summary>Operators of more than one character, longest first so each match takes the most characters.</summary>
    private static readonly string[] LongOperators = ["->>", "->", "||", "<=", "<>", "<<", ">=", ">>", "==", "!="];

    private const string ShortOperators = "-+*/%&|~<>=";

    private const string PunctuationCharacters = "(),;.";

    /// <summary>Scans the operator, punctuation or comment starting at <paramref name="start"/>.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="start">The index of its first character.</param>
    /// <returns>The token, valued as its text, or an unrecognized single character.</returns>
    internal static SqlScan Scan(string sql, int start)
    {
        if (string.CompareOrdinal(sql, start, "--", 0, 2) == 0)
        {
            return ScanLineComment(sql, start);
        }

        if (string.CompareOrdinal(sql, start, "/*", 0, 2) == 0)
        {
            return ScanBlockComment(sql, start);
        }

        string? longOperator = Array.Find(LongOperators, candidate => string.CompareOrdinal(sql, start, candidate, 0, candidate.Length) == 0);
        if (longOperator is not null)
        {
            return SqlScan.Recognized(SqlTokenKind.Operator, start + longOperator.Length, longOperator);
        }

        return ScanSingle(sql, start);
    }

    private static SqlScan ScanSingle(string sql, int start)
    {
        char character = sql[start];
        string text = character.ToString();
        if (ShortOperators.Contains(character, StringComparison.Ordinal))
        {
            return SqlScan.Recognized(SqlTokenKind.Operator, start + 1, text);
        }

        return PunctuationCharacters.Contains(character, StringComparison.Ordinal)
            ? SqlScan.Recognized(SqlTokenKind.Punctuation, start + 1, text)
            : SqlScan.Unrecognized(start + 1);
    }

    /// <summary>A <c>--</c> comment runs up to and including the next line feed, or to the end of the text.</summary>
    private static SqlScan ScanLineComment(string sql, int start)
    {
        int lineFeed = sql.IndexOf('\n', start + 2);
        return Comment(sql, start, lineFeed < 0 ? sql.Length : lineFeed + 1);
    }

    /// <summary>A <c>/*</c> comment runs up to and including the next <c>*/</c>, or to the end of the text; comments do not nest.</summary>
    private static SqlScan ScanBlockComment(string sql, int start)
    {
        int close = sql.IndexOf("*/", start + 2, StringComparison.Ordinal);
        return Comment(sql, start, close < 0 ? sql.Length : close + 2);
    }

    private static SqlScan Comment(string sql, int start, int end) => SqlScan.Recognized(SqlTokenKind.Comment, end, sql[start..end]);
}
