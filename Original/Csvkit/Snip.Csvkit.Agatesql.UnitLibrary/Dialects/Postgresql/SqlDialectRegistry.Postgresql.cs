using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Dialects.Postgresql;

namespace Snip.Csvkit.Agatesql.Dialects;

/// <summary>The <c>postgresql</c> dialect, registered by this file alone.</summary>
public static partial class SqlDialectRegistry
{
    /// <summary>
    /// Gets SQLAlchemy 2.1.10's <c>postgresql</c> dialect (<c>dialects/postgresql/base.py</c>), registered as
    /// <c>postgresql</c>. The name loads <c>PGDialect_psycopg</c> (<c>postgresql/__init__.py</c> line 99), which needs no
    /// driver to compile and whose <c>pyformat</c> parameter style (<c>psycopg.py</c> line 375) doubles <c>%</c> in a
    /// quoted name (<c>sql/compiler.py</c> lines 8196, 8276). For agate-sql's tables <c>PGDDLCompiler</c> writes what the
    /// generic compiler does: <c>get_column_specification</c> (lines 2678-2730) adds only <c>NOT NULL</c>,
    /// <c>visit_unique_constraint</c> (lines 2778-2785) no <c>INCLUDE</c> and <c>post_create_table</c> (lines 3016-3056)
    /// nothing, as agate-sql sets no <c>postgresql_</c> option.
    /// </summary>
    public static SqlDialect Postgresql { get; } =
        Register(new("postgresql", new SqlIdentifierPreparer(PostgresqlReservedWords.Words, doublePercents: true), new PostgresqlTypeCompiler(), new SqlDdlCompiler()));
}
