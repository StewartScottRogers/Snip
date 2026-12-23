using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Dialects.Mysql;

namespace Snip.Csvkit.Agatesql.Dialects;

/// <summary>The <c>mysql</c> dialect, registered by this file alone.</summary>
public static partial class SqlDialectRegistry
{
    /// <summary>
    /// Gets SQLAlchemy 2.1.10's <c>mysql</c> dialect (<c>dialects/mysql/base.py</c>), registered as <c>mysql</c>. The
    /// name loads <c>MySQLDialect_mysqldb</c> (<c>mysql/__init__.py</c> line 61), which needs no driver to compile and
    /// whose <c>format</c> parameter style (<c>mysqldb.py</c> line 134) doubles <c>%</c> in a quoted name
    /// (<c>sql/compiler.py</c> lines 8196, 8276). Names are quoted with backticks (<c>MySQLIdentifierPreparer</c>, lines
    /// 2705-2721), as no connection has turned on <c>ANSI_QUOTES</c>.
    /// </summary>
    public static SqlDialect Mysql { get; } =
        Register(new("mysql", new SqlIdentifierPreparer(MysqlReservedWords.Words, "`", doublePercents: true), new MysqlTypeCompiler(), new MysqlDdlCompiler()));
}
