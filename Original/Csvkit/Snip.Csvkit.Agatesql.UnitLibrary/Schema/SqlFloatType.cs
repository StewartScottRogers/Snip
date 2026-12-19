using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>SQLAlchemy's <c>FLOAT</c> (<c>sqlalchemy.types.FLOAT</c>), which agate-sql gives a <c>Number</c> column on <c>crate</c> and <c>sqlite</c> (<c>NUMBER_MAP</c>, table.py lines 37-40).</summary>
public sealed record SqlFloatType : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitFloat(this);
    }
}
