using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Dialects.Sqlite;

namespace Snip.Csvkit.Agatesql.Dialects;

/// <summary>The <c>sqlite</c> dialect, registered by this file alone.</summary>
public static partial class SqlDialectRegistry
{
    /// <summary>
    /// Gets SQLAlchemy 2.1.10's <c>sqlite</c> dialect (<c>dialects/sqlite/base.py</c>), registered as <c>sqlite</c>.
    /// For agate-sql's tables its compilers write what the generic ones do: <c>SQLiteDDLCompiler.get_column_specification</c>
    /// (lines 1774-1827) adds only <c>NOT NULL</c> (no default, conflict clause, primary key or computed column),
    /// <c>visit_unique_constraint</c> (lines 1858-1874) adds no <c>ON CONFLICT</c>, <c>post_create_table</c> (lines
    /// 1948-1960) nothing for a rowid table that is not strict, and <c>SQLiteTypeCompiler</c> (lines 1974-2012) changes
    /// only <c>DATETIME</c>, <c>DATE</c> and <c>TIME</c> of its own storage-format types, which agate-sql never uses (its
    /// <c>Interval</c> renders through a generic <c>DateTime</c>). Only the reserved words differ
    /// (<c>SQLiteIdentifierPreparer</c>, lines 2015-2134).
    /// </summary>
    public static SqlDialect Sqlite { get; } =
        Register(new("sqlite", new SqlIdentifierPreparer(SqliteReservedWords.Words), new SqlTypeCompiler(), new SqlDdlCompiler()));
}
