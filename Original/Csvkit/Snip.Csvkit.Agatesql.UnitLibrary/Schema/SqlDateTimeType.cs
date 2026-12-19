using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>SQLAlchemy's upper-case <c>DATETIME</c> (<c>sqlalchemy.types.DATETIME</c>), which agate-sql gives a <c>DateTime</c> column on <c>mssql</c> (<c>DATETIME_MAP</c>, table.py lines 29-31).</summary>
public sealed record SqlDateTimeType : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitDateTime(this);
    }
}
