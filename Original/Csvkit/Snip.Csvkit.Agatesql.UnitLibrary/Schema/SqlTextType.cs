using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>SQLAlchemy's <c>TEXT</c> with no length (<c>sqlalchemy.types.TEXT</c>), which agate-sql gives a <c>Text</c> column longer than <c>mysql</c> or <c>ingres</c> holds in a <c>VARCHAR</c> (table.py lines 201-207).</summary>
public sealed record SqlTextType : SqlType
{
    /// <inheritdoc/>
    public override string Compile(SqlTypeCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);
        return compiler.VisitText(this);
    }
}
