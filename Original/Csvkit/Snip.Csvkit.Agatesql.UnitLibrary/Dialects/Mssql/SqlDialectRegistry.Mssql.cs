using Snip.Csvkit.Agatesql.Dialects.Mssql;

namespace Snip.Csvkit.Agatesql.Dialects;

/// <summary>The <c>mssql</c> dialect, registered by this file alone.</summary>
public static partial class SqlDialectRegistry
{
    /// <summary>
    /// Gets SQLAlchemy 2.1.10's <c>mssql</c> dialect (<c>dialects/mssql/base.py</c>), registered as <c>mssql</c>. The
    /// name loads <c>MSDialect_pyodbc</c> (<c>mssql/__init__.py</c> line 49), which needs no driver to compile and whose
    /// parameter style doubles no <c>%</c>.
    /// </summary>
    public static SqlDialect Mssql { get; } =
        Register(new("mssql", new MssqlIdentifierPreparer(), new MssqlTypeCompiler(), new MssqlDdlCompiler()));
}
