using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>SQLAlchemy's <c>DATE</c> (<c>sqlalchemy.types.DATE</c>), which agate-sql gives a <c>Date</c> column (<c>SQL_TYPE_MAP</c>, table.py line 23).</summary>
public sealed record SqlDateType : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitDate(this);
    }
}
