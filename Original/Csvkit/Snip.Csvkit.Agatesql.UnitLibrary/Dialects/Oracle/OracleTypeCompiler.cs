using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Dialects.Oracle;

/// <summary>
/// SQLAlchemy 2.1.10's <c>OracleTypeCompiler</c> (<c>dialects/oracle/base.py</c> from line 1127) for the types
/// agate-sql gives an <c>oracle</c> column. A <c>VARCHAR</c> with no length, the only kind agate-sql gives <c>oracle</c>,
/// is <c>VARCHAR</c> (<c>_visit_varchar</c>, lines 1244-1246), and <c>DECIMAL</c>, <c>DATE</c>, <c>TIMESTAMP</c> and
/// <c>BOOLEAN</c> are written as the generic compiler writes them.
/// </summary>
internal sealed class OracleTypeCompiler : SqlTypeCompiler
{
    /// <summary>Ports <c>visit_INTERVAL</c> (lines 1148-1156) with no day or second precision, as agate-sql gives none.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The DDL text.</returns>
    public override string VisitOracleInterval(SqlOracleIntervalType type) => "INTERVAL DAY TO SECOND";
}
