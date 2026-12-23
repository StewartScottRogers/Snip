using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Dialects.Mysql;

/// <summary>
/// SQLAlchemy 2.1.10's <c>MySQLTypeCompiler</c> (<c>dialects/mysql/base.py</c> lines 2386-2702) for the types agate-sql
/// gives a <c>mysql</c> column. <c>visit_DECIMAL</c> (lines 2458-2471), <c>visit_TEXT</c> (lines 2590-2594),
/// <c>visit_DATE</c>, <c>visit_TIMESTAMP</c> and <c>visit_DATETIME</c> (lines 2563-2582) write what the generic compiler
/// does: agate-sql's types are SQLAlchemy's generic ones, so they carry no <c>UNSIGNED</c>, <c>ZEROFILL</c>, character
/// set, collation or fractional seconds. <c>Interval</c> has no MySQL type and renders as <c>DATETIME</c>.
/// </summary>
internal sealed class MysqlTypeCompiler : SqlTypeCompiler
{
    /// <summary>
    /// Ports <c>visit_VARCHAR</c> (lines 2605-2611): <c>VARCHAR(%d)</c>, a zero length included, where the generic
    /// compiler leaves one out. The length is always integral here (<c>MaxLength</c> times a whole multiplier, or
    /// <c>min_col_len</c>), so <c>%d</c> writes its integer value.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    /// <exception cref="SqlCompileException">The type has no length, as with <c>--no-constraints</c>.</exception>
    public override string VisitVarchar(SqlVarcharType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (type.Length is null)
        {
            throw new SqlCompileException("VARCHAR requires a length on dialect mysql");
        }

        BigInteger length = BigInteger.Parse(type.Length.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture);
        return string.Create(CultureInfo.InvariantCulture, $"VARCHAR({length})");
    }

    /// <summary>Ports <c>visit_BOOLEAN</c> (lines 2701-2702): <c>BOOL</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public override string VisitBoolean(SqlBooleanType type) => "BOOL";
}
