using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>
/// SQLAlchemy's <c>VARCHAR</c> (<c>sqlalchemy.types.VARCHAR</c>), which agate-sql gives a <c>Text</c> column
/// (<c>SQL_TYPE_MAP</c>, table.py line 26).
/// </summary>
/// <param name="Length">
/// The <c>length</c> argument: a <c>Decimal</c> from <c>MaxLength</c> times <c>--col-len-multiplier</c>, or the
/// <c>int</c> <c>--min-col-len</c> (table.py line 210), kept as the decimal whose <c>str()</c> SQLAlchemy writes; or
/// <see langword="null"/> when agate-sql passes none.
/// </param>
public sealed record SqlVarcharType(PythonDecimal? Length) : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitVarchar(this);
    }
}
