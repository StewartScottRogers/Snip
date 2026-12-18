namespace Snip.Csvkit.Sql.Lexing;

/// <summary>Chooses the scanner for the token that starts at an index, by its first character.</summary>
internal static class SqlTokenScanner
{
    /// <summary>The scanner for each character that opens a quoted token or a parameter.</summary>
    private static readonly Dictionary<char, Func<string, int, SqlScan>> ScannersByPrefix = new()
    {
        ['\''] = (sql, start) => SqlQuotedScanner.ScanDoubledQuote(sql, start, SqlTokenKind.String),
        ['"'] = (sql, start) => SqlQuotedScanner.ScanDoubledQuote(sql, start, SqlTokenKind.Identifier),
        ['`'] = (sql, start) => SqlQuotedScanner.ScanDoubledQuote(sql, start, SqlTokenKind.Identifier),
        ['['] = SqlQuotedScanner.ScanBracket,
        ['?'] = SqlParameterScanner.ScanNumbered,
        [':'] = SqlParameterScanner.ScanNamed,
        ['@'] = SqlParameterScanner.ScanNamed,
        ['#'] = SqlParameterScanner.ScanNamed,
        ['$'] = SqlParameterScanner.ScanNamed,
    };

    /// <summary>Scans the token starting at <paramref name="start"/>, which is not white space.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="start">The index of the token's first character.</param>
    /// <returns>What the chosen scanner found.</returns>
    internal static SqlScan Scan(string sql, int start)
    {
        if (IsBlobStart(sql, start))
        {
            return SqlQuotedScanner.ScanBlob(sql, start);
        }

        if (SqlCharacters.IsIdentifierStart(sql[start]))
        {
            return SqlWordScanner.Scan(sql, start);
        }

        if (IsNumberStart(sql, start))
        {
            return SqlNumberScanner.Scan(sql, start);
        }

        return ScannersByPrefix.TryGetValue(sql[start], out Func<string, int, SqlScan>? scanner)
            ? scanner(sql, start)
            : SqlSymbolScanner.Scan(sql, start);
    }

    /// <summary>True at an <c>x</c> or <c>X</c> that a <c>'</c> follows at once.</summary>
    private static bool IsBlobStart(string sql, int start) =>
        char.ToLowerInvariant(sql[start]) == 'x' && SqlCharacters.At(sql, start + 1) == '\'';

    /// <summary>True at a digit, or at a <c>.</c> that a digit follows at once.</summary>
    private static bool IsNumberStart(string sql, int start)
    {
        int firstDigit = sql[start] == '.' ? start + 1 : start;
        return char.IsAsciiDigit(SqlCharacters.At(sql, firstDigit));
    }
}
