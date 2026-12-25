using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The tables and views a statement reads. A view's SELECT runs when the view is first read and its rows are kept until
/// something it reads changes, so that views built on one another do not run again for each place that reads them. A view sees
/// neither the statement's common table expressions nor its rows, and a view in <c>main</c> sees only <c>main</c>
/// (observed).
/// </summary>
internal sealed class SqlTablesAndViews : ITableSource
{
    private readonly SqlCatalogue catalogue;
    private readonly SqlSelectEnvironment environment;
    private readonly Dictionary<SqlView, SqlKeptContents> kept = [];
    private bool isRunningView;

    private SqlTablesAndViews(SqlCatalogue catalogue, SqlSelectEnvironment environment)
    {
        this.catalogue = catalogue;
        this.environment = environment with { Tables = this, Reads = new SqlTableReads(Find, () => catalogue.Journal.Version) };
    }

    /// <summary>The environment of a statement, given these tables and views.</summary>
    /// <param name="catalogue">The database.</param>
    /// <param name="environment">The rest of the environment, which views' SELECTs run in but for its parameters.</param>
    internal static SqlSelectEnvironment In(SqlCatalogue catalogue, SqlSelectEnvironment environment) => new SqlTablesAndViews(catalogue, environment).environment;

    /// <inheritdoc/>
    public bool TryFindTable(SqlQualifiedName name, [NotNullWhen(true)] out SqlTableContents? table)
    {
        environment.Reads.Note(name);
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

    /// <summary>A view's columns, found as <see cref="RequireCompiles"/> does, with no rows.</summary>
    /// <exception cref="SqlException">The view does not compile.</exception>
    internal static SqlTableContents CompiledColumnsOf(SqlCatalogue catalogue, SqlSelectEnvironment environment, SqlView view) =>
        new SqlTablesAndViews(catalogue, environment with { ChecksNamesOnly = true }).ContentsOf(view);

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
        SqlKeptContents contents = environment.Reads.Of(kept.GetValueOrDefault(view), () => RowsOf(view));
        kept[view] = contents;
        return contents.Contents;
    }

    private SqlTableContents RowsOf(SqlView view)
    {
        SqlSelectResult result = Run(view);
        return environment.ChecksNamesOnly
            ? new SqlTableContents(ColumnsToCheck(view, result.Columns), [])
            : new SqlTableContents(ColumnsOf(view, result.Columns), result.Rows);
    }

    // A table's contents are made again after every change to it, and a schema table's each time.
    private object? Find(SqlQualifiedName name) =>
        catalogue.FindTableOrView(name) is SqlView view ? view : catalogue.TryFindTable(name, out SqlTableContents? table) ? table : null;

    private SqlSelectExecutor ExecutorOf(SqlView view)
    {
        string? schema = view.Schema == SqlCatalogue.TempSchema ? null : view.Schema;
        return new SqlSelectExecutor(environment with
        {
            Tables = schema is null ? this : new SqlTablesOfOneSchema(this, schema),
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
}
