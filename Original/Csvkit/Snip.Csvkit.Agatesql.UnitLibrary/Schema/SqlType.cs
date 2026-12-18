using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>
/// A SQLAlchemy column type agate-sql 0.7.3 can give a column (<c>SQL_TYPE_MAP</c> and the dialect maps,
/// <c>agatesql/table.py</c> lines 20-45). Each type sends itself to the matching <c>visit_*</c> of a dialect's type
/// compiler, as SQLAlchemy's <c>_compiler_dispatch</c> does.
/// </summary>
public abstract record SqlType
{
    /// <summary>Renders this type through the type compiler's matching visit method.</summary>
    /// <param name="compiler">The dialect's type compiler.</param>
    /// <returns>The type's DDL text.</returns>
    public abstract string Compile(SqlTypeCompiler compiler);
}
