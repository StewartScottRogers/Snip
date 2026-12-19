using System.Text;

namespace Snip.Csvkit.Sql.Lexing;

/// <summary>
/// Scans quoted tokens: 'string' literals (<c>lang_expr.html</c> section 3) and "double", `grave` and [bracket] quoted
/// identifiers (<c>lang_keywords.html</c>). A quote left open makes the rest of the text one unrecognized token.
/// </summary>
internal static class SqlQuotedScanner
{
    /// <summary>
    /// Scans a token closed by the same quote that opens it, where two quotes in a row stand for one: a string literal
    /// (<c>'</c>) or an identifier (<c>"</c> or <c>`</c>).
    /// </summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="start">The index of the opening quote.</param>
    /// <param name="kind">The kind of the token when it is closed.</param>
    /// <returns>The token, valued without its quotes and with doubled quotes collapsed.</returns>
    internal static SqlScan ScanDoubledQuote(string sql, int start, SqlTokenKind kind)
    {
        char quote = sql[start];
        StringBuilder value = new();
        int index = start + 1;
        while (index < sql.Length)
        {
            if (sql[index] != quote)
            {
                value.Append(sql[index]);
                index++;
            }
            else if (SqlCharacters.At(sql, index + 1) == quote)
            {
                value.Append(quote);
                index += 2;
            }
            else
            {
                return SqlScan.Recognized(kind, index + 1, value.ToString());
            }
        }

        return SqlScan.Unrecognized(sql.Length);
    }

    /// <summary>Scans a [bracket] quoted identifier, which ends at the first <c>]</c>: a bracket is never doubled.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="start">The index of the <c>[</c>.</param>
    /// <returns>The identifier, valued without its brackets.</returns>
    internal static SqlScan ScanBracket(string sql, int start)
    {
        int close = sql.IndexOf(']', start + 1);
        return close < 0
            ? SqlScan.Unrecognized(sql.Length)
            : SqlScan.Recognized(SqlTokenKind.Identifier, close + 1, sql[(start + 1)..close]);
    }

    /// <summary>
    /// Scans a BLOB literal, <c>x'..'</c> or <c>X'..'</c>, which ends at the next <c>'</c>. Anything but an even number
    /// of hexadecimal digits between the quotes makes the whole literal an unrecognized token.
    /// </summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="start">The index of the <c>x</c> or <c>X</c>, which a <c>'</c> follows.</param>
    /// <returns>The BLOB, valued as its hexadecimal digits.</returns>
    internal static SqlScan ScanBlob(string sql, int start)
    {
        int close = sql.IndexOf('\'', start + 2);
        if (close < 0)
        {
            return SqlScan.Unrecognized(sql.Length);
        }

        string digits = sql[(start + 2)..close];
        bool isHex = digits.Length % 2 == 0 && digits.All(char.IsAsciiHexDigit);
        return isHex ? SqlScan.Recognized(SqlTokenKind.Blob, close + 1, digits) : SqlScan.Unrecognized(close + 1);
    }
}
