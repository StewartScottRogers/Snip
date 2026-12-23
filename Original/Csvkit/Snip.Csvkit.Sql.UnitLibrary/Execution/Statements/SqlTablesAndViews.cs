using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The tables and views a statement reads. A view's SELECT runs when the view is first read and its rows are kept until the
/// catalogue changes, so that views built on one another do not run again for each place that reads them. A view sees
/// neither the statement's common table expressions nor its rows, and a view in <c>main</c> sees only <c>main</c>
/// (observed).
/// </summary>
/// <param name="catalogue">The database.</param>
/// <param name="environment">The environment of the statement, which views' SELECTs run in but for its tables and parameters.</param>
internal sealed class SqlTablesAndViews(SqlCatalogue catalogue, SqlSelectEnvironment environment) : ITableSource
{
    private readonly Dictionary<SqlView, SqlTableContents> kept = [];
    private long keptAtVersion;
    private bool isRunningView;

    /// <inheritdoc/>
    public bool TryFindTable(SqlQualifiedName name, [NotNullWhen(true)] out SqlTableContents? table)
    {
        if (catalogue.FindTableOrView(name) is not SqlView view)
        {
            return catalogue.TryFindTable(name, out table);
        }

        table = ContentsOf(view);
        return true;
    }

    /// <summary>
    /// Finds the error SQLite raises as it compiles a view's SELECT, without reading a row. Neither the names CREATE VIEW gave
    /// the view's columns nor those of a view it reads need be as many as the columns selected (observed).
    /// </summary>
    /// <exception cref="SqlException">The view reads itself, cannot be expanded or names something that does not exist.</exception>
    internal static void RequireCompiles(SqlCatalogue catalogue, SqlSelectEnvironment environment, SqlView view) =>
        new SqlTablesAndViews(catalogue, environment with { ChecksNamesOnly = true }).Run(view);

    /// <summary>Runs a view's SELECT.</summary>
    /// <exception cref="SqlException">
    /// The view reads itself or cannot be expanded (<see cref="SqlViewExpansion"/>), or its SELECT fails:
    /// <c>no such table: main.t</c>, for a name it does not qualify.
    /// </exception>
    private SqlSelectResult Run(SqlView view)
    {
        if (isRunningView)
        {
            return ExecutorOf(view).Execute(view.Select);
        }

        SqlViewExpansion.RequireAllowed(catalogue, view);
        isRunningView = true;
        try
        {
            return ExecutorOf(view).Execute(view.Select);
        }
        finally
        {
            isRunningView = false;
        }
    }

    private SqlTableContents ContentsOf(SqlView view)
    {
        if (keptAtVersion != catalogue.Journal.Version)
        {
            kept.Clear();
            keptAtVersion = catalogue.Journal.Version;
        }

        if (!kept.TryGetValue(view, out SqlTableContents? contents))
        {
            SqlSelectResult result = Run(view);
            contents = environment.ChecksNamesOnly
                ? new SqlTableContents(ColumnsToCheck(view, result.Columns), [])
                : new SqlTableContents(ColumnsOf(view, result.Columns), result.Rows);
            kept.Add(view, contents);
        }

        return contents;
    }

    private SqlSelectExecutor ExecutorOf(SqlView view)
    {
        string? schema = view.Schema == SqlCatalogue.TempSchema ? null : view.Schema;
        return new SqlSelectExecutor(environment with
        {
            Tables = schema is null ? this : new TablesOfOneSchema(this, schema),
            UnqualifiedSchema = schema,
            Parameters = new Dictionary<string, SqlValue>(),
        });
    }

    private static SqlTableColumn[] ColumnsToCheck(SqlView view, IReadOnlyList<SqlSelectedColumn> selected) =>
        view.Columns.Count == 0 || view.Columns.Count == selected.Count
            ? ColumnsOf(view, selected)
            : [.. SqlColumnNames.MakeUnique(view.Columns).Select(name => new SqlTableColumn(name, SqlAffinity.None, SqlCollations.Binary))];

    private static SqlTableColumn[] ColumnsOf(SqlView view, IReadOnlyList<SqlSelectedColumn> selected)
    {
        if (view.Columns.Count > 0 && view.Columns.Count != selected.Count)
        {
            throw new SqlException($"expected {view.Columns.Count} columns for '{view.Name}' but got {selected.Count}");
        }

        string[] names = SqlColumnNames.MakeUnique(view.Columns.Count > 0 ? view.Columns : selected.Select(column => column.ViewName));
        return [.. selected.Select((column, index) => new SqlTableColumn(names[index], column.Affinity, column.FindCollation() ?? SqlCollations.Binary))];
    }

    /// <summary>The tables and views as a view in <paramref name="schema"/> names them.</summary>
    private sealed class TablesOfOneSchema(SqlTablesAndViews tables, string schema) : ITableSource
    {
        public bool TryFindTable(SqlQualifiedName name, [NotNullWhen(true)] out SqlTableContents? table) =>
            tables.TryFindTable(name.Schema is null ? name with { Schema = schema } : name, out table);
    }
}
