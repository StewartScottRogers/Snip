using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Dialects.Mssql;

/// <summary>
/// SQLAlchemy 2.1.10's <c>MSTypeCompiler</c> (<c>dialects/mssql/base.py</c> lines 1677-1839) for the types agate-sql
/// gives an <c>mssql</c> column. <c>visit_BIT</c> (lines 1815-1816), <c>visit_DECIMAL</c>, <c>visit_DATE</c> and
/// <c>visit_DATETIME</c> write what the generic compiler does; <c>Interval</c> has no SQL Server type and renders as
/// <c>DATETIME</c> (<c>visit_datetime</c> with no time zone, lines 1723-1727). No column is <c>TEXT</c>.
/// </summary>
internal sealed class MssqlTypeCompiler : SqlTypeCompiler
{
    /// <summary>
    /// Ports <c>visit_VARCHAR</c> (lines 1767-1768) over <c>_extend</c> (lines 1678-1695): a <c>VARCHAR</c> with no
    /// length, or a length of zero, is <c>VARCHAR(max)</c>. agate-sql gives <c>mssql</c> no lengths.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public override string VisitVarchar(SqlVarcharType type)
    {
        string text = base.VisitVarchar(type);
        return text == "VARCHAR" ? "VARCHAR(max)" : text;
    }
}
