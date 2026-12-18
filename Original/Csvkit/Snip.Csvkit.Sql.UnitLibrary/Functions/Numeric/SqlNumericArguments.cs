using System.Text;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// The two ways SQLite's numeric functions read an argument. The core functions (<c>abs</c>, <c>round</c>) and the
/// summing aggregates read any value as a number, a TEXT or BLOB by its numeric prefix (<see cref="ToReal"/>,
/// <see cref="ToInteger"/>). The math functions (<c>lang_mathfunc.html</c>) take only a number or a well-formed numeric
/// TEXT, and answer NULL otherwise (<see cref="TryReadNumber"/>).
/// </summary>
internal static class SqlNumericArguments
{
    /// <summary>A non-NULL value as a REAL: a number as it is, TEXT and BLOB (its bytes as UTF-8) by numeric prefix.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The number.</returns>
    internal static double ToReal(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Integer => value.Integer,
        SqlStorageClass.Real => value.Real,
        _ => SqlNumericPrefix.ReadReal(TextOf(value)),
    };

    /// <summary>
    /// A non-NULL value as an INTEGER: a REAL truncated toward zero (held inside 64 bits), TEXT and BLOB by integer prefix
    /// (<c>'1e1'</c> is 1, observed).
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The integer.</returns>
    internal static long ToInteger(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Integer => value.Integer,
        SqlStorageClass.Real => (long)Math.Truncate(value.Real),
        _ => SqlNumericPrefix.ReadInteger(TextOf(value)),
    };

    /// <summary>
    /// Reads a math function's argument: an INTEGER or REAL as it is, a TEXT that is a well-formed number
    /// (<c>' 4 '</c>, <c>'1e3'</c>) as that number. NULL, a BLOB (<c>sqrt(x'34')</c>) and any other TEXT
    /// (<c>'4abc'</c>, <c>'1e'</c>) are not numbers here (observed, sqlite3 3.50.4).
    /// </summary>
    /// <param name="value">The argument.</param>
    /// <param name="number">The INTEGER or REAL read, or <see langword="null"/>.</param>
    /// <returns>True when the argument is a number.</returns>
    internal static bool TryReadNumber(SqlValue value, out SqlValue? number)
    {
        number = value.IsNumeric ? value : null;
        return value.IsNumeric
            || (value.StorageClass == SqlStorageClass.Text && SqlNumericText.TryRead(value.Text, out number));
    }

    /// <summary>An INTEGER or REAL as a <see cref="double"/>.</summary>
    /// <param name="number">The number.</param>
    /// <returns>The floating point value.</returns>
    internal static double AsDouble(SqlValue number) =>
        number.StorageClass == SqlStorageClass.Integer ? number.Integer : number.Real;

    private static string TextOf(SqlValue value) =>
        value.StorageClass == SqlStorageClass.Text ? value.Text : Encoding.UTF8.GetString(value.Blob.Span);
}
