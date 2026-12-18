using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>Oracle's <c>INTERVAL</c> (<c>sqlalchemy.dialects.oracle.INTERVAL</c>), which agate-sql gives a <c>TimeDelta</c> column on <c>oracle</c> (<c>INTERVAL_MAP</c>, table.py lines 42-45).</summary>
public sealed record SqlOracleIntervalType : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitOracleInterval(this);
    }
}
