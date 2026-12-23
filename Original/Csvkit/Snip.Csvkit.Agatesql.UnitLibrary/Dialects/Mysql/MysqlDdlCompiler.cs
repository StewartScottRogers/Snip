using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Dialects.Mysql;

/// <summary>
/// SQLAlchemy 2.1.10's <c>MySQLDDLCompiler</c> (<c>dialects/mysql/base.py</c> lines 2030-2384) for agate-sql's tables.
/// <c>post_create_table</c> (lines 2118-2200) writes no <c>ENGINE</c>, <c>CHARSET</c> or other option, because agate-sql
/// sets no <c>mysql_</c> option and no comment.
/// </summary>
internal sealed class MysqlDdlCompiler : SqlDdlCompiler
{
    /// <summary>
    /// Ports <c>_mysql_get_column_specification</c> (lines 2047-2116) for agate-sql's columns, which have no comment,
    /// default or <c>AUTO_INCREMENT</c>: the generic text, and an explicit <c>NULL</c> after a nullable <c>TIMESTAMP</c>
    /// (lines 2065-2075).
    /// </summary>
    /// <param name="column">The column.</param>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The column's line.</returns>
    protected override string GetColumnSpecification(SqlColumn column, SqlDialect dialect)
    {
        string specification = base.GetColumnSpecification(column, dialect);
        return column.Nullable && column.Type is SqlTimestampType ? specification + " NULL" : specification;
    }
}
