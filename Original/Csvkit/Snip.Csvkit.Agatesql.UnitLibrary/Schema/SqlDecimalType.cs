using System.Numerics;
using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>
/// SQLAlchemy's <c>DECIMAL</c> (<c>sqlalchemy.types.DECIMAL</c>), which agate-sql gives a <c>Number</c> column on
/// every dialect but <c>crate</c> and <c>sqlite</c> (table.py line 190).
/// </summary>
/// <param name="Precision">The <c>precision</c> argument: 38 on <c>ingres</c>, <c>mssql</c>, <c>mysql</c> and <c>oracle</c> (table.py line 224), else <see langword="null"/>.</param>
/// <param name="Scale">The <c>scale</c> argument: the column's <c>MaxPrecision</c> where a precision is given (table.py line 225), else <see langword="null"/>.</param>
public sealed record SqlDecimalType(BigInteger? Precision, BigInteger? Scale) : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitDecimal(this);
    }
}
