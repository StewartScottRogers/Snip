namespace Snip.Csvkit.Sql.Lexing;

/// <summary>
/// Scans numeric literals (<c>lang_expr.html</c> section 3): decimal integers, reals with a decimal point or an
/// exponent, and <c>0x</c> hexadecimal integers, each allowing one <c>_</c> between two digits (SQLite 3.46.0 and later).
/// A number followed at once by a name character, or with a misplaced <c>_</c>, is one unrecognized token running to
/// the end of those characters, as SQLite reports <c>1abc</c>, <c>0x</c> and <c>1__0</c>.
/// </summary>
internal static class SqlNumberScanner
{
    /// <summary>Scans the number starting at <paramref name="start"/>.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="start">The index of the number's first character: a digit, or a <c>.</c> that a digit follows.</param>
    /// <returns>The number, valued without its digit separators.</returns>
    internal static SqlScan Scan(string sql, int start)
    {
        if (IsHexadecimalStart(sql, start))
        {
            int hexEnd = SqlCharacters.SkipWhile(sql, start + 2, IsHexDigitOrSeparator);
            return Finish(sql, start, hexEnd, SqlTokenKind.HexInteger, char.IsAsciiHexDigit);
        }

        return ScanDecimal(sql, start);
    }

    /// <summary>Scans a decimal literal: digits, then an optional fraction, then an optional exponent.</summary>
    private static SqlScan ScanDecimal(string sql, int start)
    {
        int integerEnd = SkipDigits(sql, start);
        int fractionEnd = SqlCharacters.At(sql, integerEnd) == '.' ? SkipDigits(sql, integerEnd + 1) : integerEnd;
        int exponentDigits = ExponentDigitsStart(sql, fractionEnd);
        int end = exponentDigits > fractionEnd ? SkipDigits(sql, exponentDigits) : fractionEnd;
        SqlTokenKind kind = end > integerEnd ? SqlTokenKind.Real : SqlTokenKind.Integer;
        return Finish(sql, start, end, kind, char.IsAsciiDigit);
    }

    /// <summary>True at <c>0x</c> or <c>0X</c> that a hexadecimal digit follows at once.</summary>
    private static bool IsHexadecimalStart(string sql, int start) =>
        string.Compare(sql, start, "0x", 0, 2, StringComparison.OrdinalIgnoreCase) == 0
        && char.IsAsciiHexDigit(SqlCharacters.At(sql, start + 2));

    private static bool IsHexDigitOrSeparator(char character) => char.IsAsciiHexDigit(character) || character == '_';

    private static bool IsDigitOrSeparator(char character) => char.IsAsciiDigit(character) || character == '_';

    private static int SkipDigits(string sql, int index) => SqlCharacters.SkipWhile(sql, index, IsDigitOrSeparator);

    /// <summary>
    /// Where an exponent's digits start when an exponent begins at <paramref name="index"/>: <c>e</c> or <c>E</c>, an
    /// optional sign, then a digit. Otherwise <paramref name="index"/> itself, and the <c>e</c> is a name character.
    /// </summary>
    private static int ExponentDigitsStart(string sql, int index)
    {
        if (char.ToLowerInvariant(SqlCharacters.At(sql, index)) != 'e')
        {
            return index;
        }

        int digits = "+-".Contains(SqlCharacters.At(sql, index + 1), StringComparison.Ordinal) ? index + 2 : index + 1;
        return char.IsAsciiDigit(SqlCharacters.At(sql, digits)) ? digits : index;
    }

    private static SqlScan Finish(string sql, int start, int end, SqlTokenKind kind, Func<char, bool> isDigit)
    {
        int tail = SqlCharacters.SkipWhile(sql, end, SqlCharacters.IsIdentifierPart);
        string literal = sql[start..end];
        if (tail > end || !HasOnlySeparatorsBetweenDigits(literal, isDigit))
        {
            return SqlScan.Unrecognized(tail);
        }

        return SqlScan.Recognized(kind, end, literal.Replace("_", string.Empty, StringComparison.Ordinal));
    }

    private static bool HasOnlySeparatorsBetweenDigits(string literal, Func<char, bool> isDigit)
    {
        for (int index = literal.IndexOf('_', StringComparison.Ordinal); index >= 0; index = literal.IndexOf('_', index + 1))
        {
            if (!IsBetweenDigits(literal, index, isDigit))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>True when digits stand on both sides of <paramref name="index"/>; the literal never starts with <c>_</c>.</summary>
    private static bool IsBetweenDigits(string literal, int index, Func<char, bool> isDigit) =>
        isDigit(literal[index - 1]) && isDigit(SqlCharacters.At(literal, index + 1));
}
