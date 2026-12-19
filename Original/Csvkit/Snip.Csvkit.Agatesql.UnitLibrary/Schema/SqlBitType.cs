using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>SQL Server's <c>BIT</c> (<c>sqlalchemy.dialects.mssql.BIT</c>), which agate-sql gives a <c>Boolean</c> column on <c>mssql</c> (<c>BOOLEAN_MAP</c>, table.py lines 33-35).</summary>
public sealed record SqlBitType : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitBit(this);
    }
}
