using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Schema;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Select;
using Snip.Csvkit.Sql.Parsing.Statements;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Agatesql.Loading;

/// <summary>
/// The <c>sql_table.insert()</c> agate-sql 0.7.3's <c>to_sql</c> executes (<c>agatesql/table.py</c> lines 291-303), its
/// text written as SQLAlchemy 2.1.10's <c>visit_insert</c> writes it (<c>sql/compiler.py</c> lines 6444-6568).
/// </summary>
/// <param name="preparer">Quotes the names.</param>
/// <param name="table">The table.</param>
/// <param name="prefixes">The <c>prefix_with</c> texts, in order.</param>
internal sealed class AgateSqlInsert(SqlIdentifierPreparer preparer, SqlTable table, IReadOnlyList<string> prefixes)
{
    /// <summary>
    /// Runs the INSERT for one batch. The names are quoted first, then every value is converted before SQLite reads the statement or any row is written,
    /// as SQLAlchemy processes all of an execution's parameters first. An empty batch has no parameters, and so runs
    /// once as <c>DEFAULT VALUES</c>.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="rows">The batch.</param>
    /// <exception cref="SqlException">SQLite's error, a prefix's syntax error included.</exception>
    internal void Execute(SqlSession session, IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        if (rows.Count == 0)
        {
            session.Execute(InsertInto() + " DEFAULT VALUES");
            return;
        }

        string sql = InsertValues();
        SqlValue[][] values = [.. rows.Select(row => row.Select(AgateSqlValueBinder.Bind).ToArray())];
        SqlInsertStatement statement = Parse(sql);
        session.InsertRows(statement.Table, statement.Columns, values, statement.OrConflict);
    }

    /// <summary><c>INSERT</c>, each prefix (<c>_generate_prefixes</c>, lines 5587-5595), <c>INTO</c> and the table.</summary>
    private string InsertInto() =>
        "INSERT " + string.Concat(prefixes.Select(prefix => prefix + " ")) + "INTO " + preparer.FormatTable(table);

    /// <summary>The statement for one row, with a parameter for each column.</summary>
    private string InsertValues()
    {
        string columns = string.Join(", ", table.Columns.Select(preparer.FormatColumn));
        string parameters = string.Join(", ", table.Columns.Select(_ => "?"));
        return $"{InsertInto()} ({columns}) VALUES ({parameters})";
    }

    /// <summary>The statement as SQLite's parser reads it, so that a prefix means, or fails as, what its text says.</summary>
    private static SqlInsertStatement Parse(string sql) => (SqlInsertStatement)SqlStatementParser.Parse(sql, new SqlSelectParser())[0];
}
