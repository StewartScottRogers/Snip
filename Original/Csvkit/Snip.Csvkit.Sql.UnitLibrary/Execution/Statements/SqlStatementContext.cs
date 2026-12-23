using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>What one statement runs with: the catalogue, the SELECT executor its subqueries run through, and the evaluator.</summary>
internal sealed class SqlStatementContext
{
    /// <summary>Creates the context of a statement over a catalogue.</summary>
    internal SqlStatementContext(SqlCatalogue catalogue, SqlSelectExecutor select, SqlStatementOutcome outcome)
    {
        Outcome = outcome;
        Catalogue = catalogue;
        Select = select;
        Evaluator = new SqlExpressionEvaluator(select.Environment.Functions);
    }

    /// <summary>The database.</summary>
    internal SqlCatalogue Catalogue { get; }

    /// <summary>Runs subqueries and INSERT's SELECT.</summary>
    internal SqlSelectExecutor Select { get; }

    /// <summary>Evaluates expressions.</summary>
    internal SqlExpressionEvaluator Evaluator { get; }

    /// <summary>What the statement leaves for the executor.</summary>
    internal SqlStatementOutcome Outcome { get; }

    /// <summary>The table a statement changes.</summary>
    /// <exception cref="SqlException">
    /// <c>cannot modify v because it is a view</c>, once the view's SELECT has been found to compile (observed); or no table has
    /// the name.
    /// </exception>
    internal SqlTable RequireTable(SqlQualifiedName name)
    {
        RequireViewCompiles(name);
        return Catalogue.RequireTable(name);
    }

    /// <summary>Whether <c>PRAGMA table_info</c> lists columns for a name: a table's, a view's or a schema table's.</summary>
    /// <exception cref="SqlException">The name is a view's whose SELECT does not compile (observed).</exception>
    internal bool HasColumns(SqlQualifiedName name)
    {
        RequireViewCompiles(name);
        return Catalogue.FindTableOrView(name) is not null || Catalogue.TryFindTable(name, out _);
    }

    /// <summary>
    /// The context whose subqueries also see a WITH clause's tables. With no WITH it is this one; with one and no
    /// common table binder, <c>WITH is not supported yet</c>, as the SELECT executor says.
    /// </summary>
    internal SqlStatementContext With(SqlList<SqlCommonTableExpression> with)
    {
        if (with.Count == 0)
        {
            return this;
        }

        ISqlCommonTableBinder binder = Select.Environment.CommonTables ?? throw new SqlException(SqlSelectExecutor.WithNotSupported);
        ITableSource tables = binder.Bind(with, Select, null);
        return new SqlStatementContext(Catalogue, new SqlSelectExecutor(Select.Environment with { Tables = tables }), Outcome);
    }

    private void RequireViewCompiles(SqlQualifiedName name)
    {
        if (Catalogue.FindTableOrView(name) is SqlView view)
        {
            SqlTablesAndViews.RequireCompiles(Catalogue, Select.Environment, view);
        }
    }
}
