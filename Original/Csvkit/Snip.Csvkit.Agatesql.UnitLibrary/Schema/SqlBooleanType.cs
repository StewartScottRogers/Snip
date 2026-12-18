using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>SQLAlchemy's <c>BOOLEAN</c> (<c>sqlalchemy.types.BOOLEAN</c>), which agate-sql gives a <c>Boolean</c> column on every dialect but <c>mssql</c> (table.py line 188).</summary>
public sealed record SqlBooleanType : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitBoolean(this);
    }
}
