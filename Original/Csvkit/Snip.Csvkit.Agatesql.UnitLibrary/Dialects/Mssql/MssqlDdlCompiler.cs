using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Dialects.Mssql;

/// <summary>
/// SQLAlchemy 2.1.10's <c>MSDDLCompiler</c> (<c>dialects/mssql/base.py</c> from line 2615) for agate-sql's tables.
/// <c>visit_unique_constraint</c> (lines 2811-2833) writes what the generic compiler does, as agate-sql names no
/// constraint and sets no <c>mssql_clustered</c>.
/// </summary>
internal sealed class MssqlDdlCompiler : SqlDdlCompiler
{
    /// <summary>
    /// Ports <c>get_column_specification</c> (lines 2616-2677) for agate-sql's columns, which have no default, identity,
    /// primary key or computed value: every column says <c>NULL</c> or <c>NOT NULL</c>.
    /// </summary>
    /// <param name="column">The column.</param>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The column's line.</returns>
    protected override string GetColumnSpecification(SqlColumn column, SqlDialect dialect)
    {
        string specification = base.GetColumnSpecification(column, dialect);
        return column.Nullable ? specification + " NULL" : specification;
    }
}
