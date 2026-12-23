using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Dialects.Postgresql;

/// <summary>
/// SQLAlchemy 2.1.10's <c>PGTypeCompiler</c> (<c>dialects/postgresql/base.py</c> lines 3122-3310) for the types agate-sql
/// gives a <c>postgresql</c> column. Only <c>TIMESTAMP</c> differs from the generic compiler: <c>visit_INTERVAL</c> (lines
/// 3258-3264) writes <c>INTERVAL</c> alone, as agate-sql gives neither fields nor a precision, and <c>visit_datetime</c>,
/// <c>visit_FLOAT</c> and <c>visit_BIT</c> are for types agate-sql gives only other dialects.
/// </summary>
internal sealed class PostgresqlTypeCompiler : SqlTypeCompiler
{
    /// <summary>
    /// Ports <c>visit_TIMESTAMP</c> (lines 3238-3246) for agate-sql's <c>TIMESTAMP()</c>, which has no precision and no
    /// time zone: <c>TIMESTAMP WITHOUT TIME ZONE</c>.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public override string VisitTimestamp(SqlTimestampType type) => "TIMESTAMP WITHOUT TIME ZONE";
}
