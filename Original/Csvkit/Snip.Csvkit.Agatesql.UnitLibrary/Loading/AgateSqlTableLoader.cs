using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Dialects;
using Snip.Csvkit.Agatesql.Schema;
using Snip.Csvkit.Agatesql.Tables;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Errors;
using Snip.Csvkit.Sql.Session;

namespace Snip.Csvkit.Agatesql.Loading;

/// <summary>
/// agate-sql 0.7.3's <c>Table.to_sql</c> (<c>agatesql/table.py</c> lines 241-310) on a <see cref="SqlSession"/>, whose
/// dialect is always <c>sqlite</c>: what csvsql runs for each input when it has a connection.
/// </summary>
public static class AgateSqlTableLoader
{
    /// <summary>
    /// Creates the table and inserts its rows, as the options say. Rows go into the session's transaction, which is left
    /// open for the caller to commit.
    /// </summary>
    /// <param name="table">The agate table.</param>
    /// <param name="session">The session.</param>
    /// <param name="tableOptions">The SQL table's name and shape; <see cref="AgateSqlTableOptions.Dialect"/> is ignored.</param>
    /// <param name="loadOptions">Whether to drop, create and insert, and how.</param>
    /// <exception cref="SqlStatementException">
    /// SQLite's error, such as <c>table t already exists</c>, or <c>OverflowError</c> or <c>ValueError</c> for a value
    /// SQLAlchemy cannot convert, with SQLAlchemy's type name and text.
    /// </exception>
    /// <exception cref="PythonException">
    /// What <see cref="AgateSqlTable.Make"/> or the DDL compiler raises, or <c>ZeroDivisionError</c> for a chunk size
    /// of zero.
    /// </exception>
    public static void Load(AgateTable table, SqlSession session, AgateSqlTableOptions tableOptions, AgateSqlLoadOptions loadOptions)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(tableOptions);
        ArgumentNullException.ThrowIfNull(loadOptions);
        SqlDialect dialect = SqlDialectRegistry.Sqlite;
        SqlTable sqlTable = AgateSqlTable.Make(table, tableOptions with { Dialect = dialect.Name });
        if (loadOptions.Create)
        {
            Create(session, dialect, sqlTable, loadOptions);
        }

        if (loadOptions.Insert)
        {
            AgateSqlInsert insert = new(dialect.Preparer, sqlTable, loadOptions.Prefixes);
            foreach (IReadOnlyList<IReadOnlyList<object?>> batch in AgateSqlRowBatches.Split(table.Rows, loadOptions.ChunkSize))
            {
                insert.Execute(session, batch);
            }
        }
    }

    /// <summary>
    /// Lines 284-288: <c>drop(checkfirst=True)</c> with <c>overwrite</c>, then
    /// <c>create(checkfirst=create_if_not_exists)</c>. <c>checkfirst</c> looks for the table and skips the statement;
    /// no <c>IF EXISTS</c> or <c>IF NOT EXISTS</c> is written (SQLAlchemy 2.1.10 <c>sql/ddl.py</c> lines 1407-1418 and
    /// 1651-1662).
    /// </summary>
    private static void Create(SqlSession session, SqlDialect dialect, SqlTable table, AgateSqlLoadOptions options)
    {
        if (options.Overwrite && HasTable(session, dialect.Preparer, table))
        {
            AgateSqlDriver.Execute(session, "\nDROP TABLE " + dialect.Preparer.FormatTable(table));
        }

        if (!options.CreateIfNotExists || !HasTable(session, dialect.Preparer, table))
        {
            AgateSqlDriver.Execute(session, dialect.CompileCreateTable(table));
        }
    }

    /// <summary>
    /// Ports <c>SQLiteDialect.has_table</c> (<c>dialects/sqlite/base.py</c> lines 2425-2436, 3131-3156): with no schema,
    /// a table or view in <c>main</c>, then in <c>temp</c>; with one, only a schema <c>get_schema_names</c> lists (lines
    /// 2361-2365), which leaves out <c>temp</c> and compares case, so only <c>main</c>. A view that does not compile is the
    /// PRAGMA's error, before anything is dropped or created.
    /// </summary>
    private static bool HasTable(SqlSession session, SqlIdentifierPreparer preparer, SqlTable table) => table.Schema switch
    {
        null => HasTableInfo(session, preparer, "main", "main", table.Name) || HasTableInfo(session, preparer, "temp", "temp", table.Name),
        "main" => HasTableInfo(session, preparer, "main", preparer.QuoteIdentifier("main"), table.Name),
        _ => false,
    };

    private static bool HasTableInfo(SqlSession session, SqlIdentifierPreparer preparer, string schema, string schemaInSql, string name)
    {
        bool found = false;
        AgateSqlDriver.Run(
            $"PRAGMA {schemaInSql}.table_info({preparer.QuoteIdentifier(name)})",
            () => SqlStatementParameters.None,
            () => found = session.HasTableOrView(new SqlQualifiedName(schema, name)));
        return found;
    }
}
