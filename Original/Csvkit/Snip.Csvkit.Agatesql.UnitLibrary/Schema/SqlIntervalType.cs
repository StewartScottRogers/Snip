using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>SQLAlchemy's generic <c>Interval</c> (<c>sqlalchemy.types.Interval</c>, a <c>TypeDecorator</c> over <c>DateTime</c>), which agate-sql gives a <c>TimeDelta</c> column on every dialect but <c>postgresql</c> and <c>oracle</c> (table.py line 191).</summary>
public sealed record SqlIntervalType : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitInterval(this);
    }
}
