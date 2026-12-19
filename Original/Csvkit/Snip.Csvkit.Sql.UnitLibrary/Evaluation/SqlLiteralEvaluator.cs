using System.Globalization;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// A literal's value (sqlite.org <c>lang_expr.html</c> section 3). A decimal integer beyond 64 bits is a REAL; a
/// hexadecimal one is a 64-bit two's-complement integer of at most sixteen significant digits, so
/// <c>0x8000000000000000</c> is -9223372036854775808 and a longer one is <c>hex literal too big: 0x...</c> (observed,
/// sqlite3 3.50.4). <c>CURRENT_TIME</c>, <c>CURRENT_DATE</c> and <c>CURRENT_TIMESTAMP</c> are the statement's time in UTC
/// (<c>lang_createtable.html</c>, "HH:MM:SS", "YYYY-MM-DD", "YYYY-MM-DD HH:MM:SS").
/// </summary>
internal static class SqlLiteralEvaluator
{
    private const int MostHexDigits = 16;

    private static readonly Dictionary<SqlLiteralKind, string> TimeFormats = new()
    {
        [SqlLiteralKind.CurrentTime] = "HH:mm:ss",
        [SqlLiteralKind.CurrentDate] = "yyyy-MM-dd",
        [SqlLiteralKind.CurrentTimestamp] = "yyyy-MM-dd HH:mm:ss",
    };

    /// <summary>The literal's value.</summary>
    /// <exception cref="SqlException">A hexadecimal literal has more than sixteen significant digits.</exception>
    internal static SqlValue Evaluate(SqlLiteralExpression literal, ISqlEvaluationScope scope) => literal.Kind switch
    {
        SqlLiteralKind.Null => SqlValue.Null,
        SqlLiteralKind.Integer => long.TryParse(literal.Value, NumberStyles.None, CultureInfo.InvariantCulture, out long integer)
            ? SqlValue.FromInteger(integer)
            : SqlValue.FromReal(ParseReal(literal.Value)),
        SqlLiteralKind.Real => SqlValue.FromReal(ParseReal(literal.Value)),
        SqlLiteralKind.HexInteger => SqlValue.FromInteger(ParseHex(literal.Value)),
        SqlLiteralKind.String => SqlValue.FromText(literal.Value),
        SqlLiteralKind.Blob => SqlValue.FromBlob(Convert.FromHexString(literal.Value)),
        _ => SqlValue.FromText(scope.StatementTime.UtcDateTime.ToString(TimeFormats[literal.Kind], CultureInfo.InvariantCulture)),
    };

    /// <summary>A hexadecimal literal's value, <c>0x</c> included in <paramref name="literal"/>.</summary>
    /// <exception cref="SqlException">It has more than sixteen significant digits.</exception>
    internal static long ParseHex(string literal)
    {
        string digits = literal[2..].TrimStart('0');
        if (digits.Length > MostHexDigits)
        {
            throw new SqlException($"hex literal too big: {literal}");
        }

        return digits.Length == 0 ? 0 : unchecked((long)ulong.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
    }

    private static double ParseReal(string literal) => double.Parse(literal, NumberStyles.Float, CultureInfo.InvariantCulture);
}
