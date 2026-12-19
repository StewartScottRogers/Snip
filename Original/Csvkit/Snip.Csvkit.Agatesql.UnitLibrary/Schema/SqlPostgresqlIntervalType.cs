using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>PostgreSQL's <c>INTERVAL</c> (<c>sqlalchemy.dialects.postgresql.INTERVAL</c>), which agate-sql gives a <c>TimeDelta</c> column on <c>postgresql</c> (<c>INTERVAL_MAP</c>, table.py lines 42-45).</summary>
public sealed record SqlPostgresqlIntervalType : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitPostgresqlInterval(this);
    }
}
