using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Dialects.Oracle;

namespace Snip.Csvkit.Agatesql.Dialects;

/// <summary>The <c>oracle</c> dialect, registered by this file alone.</summary>
public static partial class SqlDialectRegistry
{
    /// <summary>
    /// Gets SQLAlchemy 2.1.10's <c>oracle</c> dialect (<c>dialects/oracle/base.py</c>), registered as <c>oracle</c>. The
    /// name loads <c>OracleDialect_oracledb</c> (<c>oracle/__init__.py</c> line 50), which needs no driver to compile and
    /// whose parameter style doubles no <c>%</c>. Its DDL compiler writes what the generic one does for agate-sql's
    /// tables: <c>post_create_table</c> (lines 1991-2018) adds nothing, as agate-sql sets no <c>oracle_</c> option.
    /// </summary>
    public static SqlDialect Oracle { get; } =
        Register(new("oracle", new OracleIdentifierPreparer(), new OracleTypeCompiler(), new SqlDdlCompiler()));
}
