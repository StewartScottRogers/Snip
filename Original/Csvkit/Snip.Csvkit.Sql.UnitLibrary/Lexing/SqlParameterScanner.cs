namespace Snip.Csvkit.Sql.Lexing;

/// <summary>Scans parameters (<c>lang_expr.html</c> section 4), each valued as its whole text, prefix included.</summary>
internal static class SqlParameterScanner
{
    /// <summary>Scans <c>?</c> or <c>?NNN</c>: a question mark and the ASCII digits after it, if any.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="start">The index of the <c>?</c>.</param>
    /// <returns>The parameter. Whether NNN is in range is the parser's question, not the lexer's.</returns>
    internal static SqlScan ScanNumbered(string sql, int start)
    {
        int end = SqlCharacters.SkipWhile(sql, start + 1, char.IsAsciiDigit);
        return Parameter(sql, start, end);
    }

    /// <summary>
    /// Scans <c>:AAAA</c>, <c>@AAAA</c>, <c>#AAAA</c> or <c>$AAAA</c>: the prefix, then name characters and <c>::</c>
    /// pairs, then optionally a Tcl-style suffix in parentheses holding no white space. A name with no name character
    /// (<c>$</c>, <c>$::</c>) is unrecognized, as is a suffix that white space or the end of the text interrupts.
    /// </summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="start">The index of the prefix.</param>
    /// <returns>The parameter.</returns>
    internal static SqlScan ScanNamed(string sql, int start)
    {
        int end = SkipName(sql, start + 1);
        bool hasNameCharacter = sql.AsSpan(start + 1, end - start - 1).ContainsAnyExcept(':');
        if (!hasNameCharacter)
        {
            return SqlScan.Unrecognized(end);
        }

        return SqlCharacters.At(sql, end) == '(' ? ScanSuffix(sql, start, end) : Parameter(sql, start, end);
    }

    /// <summary>The index after the name characters and <c>::</c> pairs that start at <paramref name="index"/>.</summary>
    private static int SkipName(string sql, int index)
    {
        int position = index;
        while (true)
        {
            if (SqlCharacters.IsIdentifierPart(SqlCharacters.At(sql, position)))
            {
                position++;
            }
            else if (string.CompareOrdinal(sql, position, "::", 0, 2) == 0)
            {
                position += 2;
            }
            else
            {
                return position;
            }
        }
    }

    private static SqlScan ScanSuffix(string sql, int start, int open)
    {
        int index = SqlCharacters.SkipWhile(sql, open + 1, character => character != ')' && !SqlCharacters.IsSpace(character));
        return SqlCharacters.At(sql, index) == ')' ? Parameter(sql, start, index + 1) : SqlScan.Unrecognized(index);
    }

    private static SqlScan Parameter(string sql, int start, int end) => SqlScan.Recognized(SqlTokenKind.Parameter, end, sql[start..end]);
}
