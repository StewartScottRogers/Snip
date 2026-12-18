using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>SQLAlchemy's <c>TIMESTAMP</c> (<c>sqlalchemy.types.TIMESTAMP</c>), which agate-sql gives a <c>DateTime</c> column on every dialect but <c>mssql</c> (table.py line 189).</summary>
public sealed record SqlTimestampType : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitTimestamp(this);
    }
}
