using System.Text;
using Snip.Csvkit.Sql.Functions.Scalar;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// Turns a value too big to make into SQLite's error, <c>string or blob too big</c> (observed past a billion bytes, sqlite3
/// 3.50.4). Columns generated from one another double a text's length with each, so a few lines of SQL can ask for one.
/// </summary>
internal static class SqlValueSize
{
    /// <summary>Two texts joined.</summary>
    /// <exception cref="SqlException">They come to more than a billion bytes, or than there is memory for.</exception>
    internal static SqlValue Join(string left, string right)
    {
        SqlScalarArguments.RequireLength((long)Encoding.UTF8.GetByteCount(left) + Encoding.UTF8.GetByteCount(right));
        return Make(() => SqlValue.FromText(left + right));
    }

    /// <summary>Makes a value.</summary>
    /// <exception cref="SqlException">It is longer than .NET lets text be, or than there is memory for.</exception>
    internal static SqlValue Make(Func<SqlValue> make)
    {
        try
        {
            return make();
        }
        catch (OutOfMemoryException)
        {
            throw new SqlException("string or blob too big", PythonSqliteErrorClass.DataError);
        }
    }
}
