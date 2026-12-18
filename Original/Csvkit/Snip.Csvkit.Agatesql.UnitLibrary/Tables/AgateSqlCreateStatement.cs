using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Dialects;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Tables;

/// <summary>agate-sql 0.7.3's <c>Table.to_sql_create_statement</c> (<c>agatesql/table.py</c> lines 313-337), which csvsql prints with no <c>--db</c> and no <c>--query</c>.</summary>
public static class AgateSqlCreateStatement
{
    /// <summary>
    /// Ports <c>to_sql_create_statement</c>: <c>make_sql_table</c> with the table name, dialect, schema, constraints
    /// and UNIQUE columns, but not <c>min_col_len</c> or <c>col_len_multiplier</c>, which it does not pass (lines
    /// 329-330), so their defaults of 1 apply; then the dialect loaded by name, <c>CreateTable</c> compiled, stripped,
    /// and <c>;</c> added.
    /// </summary>
    /// <param name="table">The agate table.</param>
    /// <param name="options">The options; <see cref="AgateSqlTableOptions.MinColLen"/> and <see cref="AgateSqlTableOptions.ColLenMultiplier"/> are ignored.</param>
    /// <returns>The statement, ending in <c>);</c> with no newline.</returns>
    /// <exception cref="PythonException">What <see cref="AgateSqlTable.Make"/> raises, <c>NoSuchModuleError</c> for an unknown dialect, or a <see cref="SqlCompileException"/>.</exception>
    public static string Create(AgateTable table, AgateSqlTableOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        SqlTable sqlTable = AgateSqlTable.Make(table, options with { MinColLen = BigInteger.One, ColLenMultiplier = BigInteger.One });
        SqlDialect dialect = SqlDialectRegistry.Load(options.Dialect);
        return dialect.CompileCreateTable(sqlTable).Trim() + ";";
    }
}
