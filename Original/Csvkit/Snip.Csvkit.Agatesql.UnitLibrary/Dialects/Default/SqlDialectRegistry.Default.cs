using Snip.Csvkit.Agatesql.Compiling;

namespace Snip.Csvkit.Agatesql.Dialects;

/// <summary>The default dialect, which csvsql uses with no <c>--dialect</c>.</summary>
public static partial class SqlDialectRegistry
{
    /// <summary>
    /// Gets SQLAlchemy's <c>StrCompileDialect</c> (<c>engine/default.py</c> lines 1434-1455), which <c>compile()</c> uses
    /// when agate-sql passes no dialect (table.py line 335): the generic <c>DDLCompiler</c>, the generic type compiler
    /// (<c>StrSQLTypeCompiler</c> renders agate-sql's types as <c>GenericTypeCompiler</c> does) and the generic
    /// <c>IdentifierPreparer</c> with <c>RESERVED_WORDS</c>. Its name is <c>default</c>, which <c>--dialect</c> does not
    /// accept, so it is not registered by name.
    /// </summary>
    public static SqlDialect Default { get; } =
        new("default", new SqlIdentifierPreparer(GenericReservedWords.Words), new SqlTypeCompiler(), new SqlDdlCompiler());
}
