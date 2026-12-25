using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>What one statement runs with: the catalogue, the SELECT executor its subqueries run through, and the evaluator.</summary>
internal sealed class SqlStatementContext
{
    // The tables as the statement names them, without those of a WITH clause.
    private readonly ITableSource tables;

    /// <summary>Creates the context of a statement over a catalogue.</summary>
    internal SqlStatementContext(SqlCatalogue catalogue, SqlSelectExecutor select, SqlStatementOutcome outcome)
    {
        Outcome = outcome;
        Catalogue = catalogue;
        Select = select;
        tables = select.Environment.Tables;
    }

    private SqlStatementContext(SqlStatementContext source, SqlSelectExecutor select, SqlConflictResolution? inheritedConflict, SqlTableRowScope? triggerRow)
    {
        Outcome = source.Outcome;
        Catalogue = source.Catalogue;
        Select = select;
        tables = source.tables;
        InheritedConflict = inheritedConflict;
        TriggerRow = triggerRow;
    }

    /// <summary>The database.</summary>
    internal SqlCatalogue Catalogue { get; }

    /// <summary>Runs subqueries and INSERT's SELECT.</summary>
    internal SqlSelectExecutor Select { get; }

    /// <summary>Evaluates expressions.</summary>
    internal SqlExpressionEvaluator Evaluator => Select.Evaluator;

    /// <summary>What the statement leaves for the executor.</summary>
    internal SqlStatementOutcome Outcome { get; }

    /// <summary>
    /// In a trigger, what the statement that fired it does about a conflict, which overrides the <c>OR</c> of the trigger's own
    /// statements but not their ON CONFLICT clauses (observed); null when it does not say, and outside a trigger.
    /// </summary>
    internal SqlConflictResolution? InheritedConflict { get; }

    /// <summary>What a statement here does about a conflict: what it inherits, else its own <c>OR</c>, or null.</summary>
    internal SqlConflictResolution? ConflictFor(SqlConflictResolution? own) => InheritedConflict ?? own;

    /// <summary>In a trigger, the row that fired it, as <c>OLD</c> and <c>NEW</c>; else null.</summary>
    internal SqlTableRowScope? TriggerRow { get; }

    /// <summary>The table or view of this name, or null; in a trigger outside <c>temp</c> a name without a schema is one of the trigger's.</summary>
    internal SqlTableOrView? FindTableOrView(SqlQualifiedName name) => Catalogue.FindTableOrView(InSchema(name));

    /// <summary>A view's columns and rows, whatever a WITH clause may call by its name.</summary>
    /// <exception cref="SqlException">The view's SELECT fails.</exception>
    internal SqlTableContents ContentsOf(SqlView view)
    {
        tables.TryFindTable(new SqlQualifiedName(view.Schema, view.Name), out SqlTableContents? contents);
        return contents!;
    }

    /// <summary>
    /// The context of a trigger that this statement fires, which sees neither its WITH clause's tables nor its row: a trigger of
    /// <c>main</c> sees only <c>main</c>, one of <c>temp</c> every schema (observed).
    /// </summary>
    /// <param name="triggerSchema">The schema the trigger is in.</param>
    /// <param name="conflict">What the statement does about a conflict, or null when it does not say.</param>
    internal SqlStatementContext ForTrigger(string triggerSchema, SqlConflictResolution? conflict)
    {
        string? schema = triggerSchema == SqlCatalogue.TempSchema ? null : triggerSchema;
        SqlSelectEnvironment environment = InOneSchema(Select.Environment with { Tables = tables, Subqueries = null }, schema);
        return new SqlStatementContext(this, new SqlSelectExecutor(environment), conflict, null);
    }

    /// <summary>The context of a trigger's statements, which read the row that fired it.</summary>
    internal SqlStatementContext WithTriggerRow(SqlTableRowScope row) => new(this, Select, InheritedConflict, row);

    /// <summary>
    /// The error that ends the statement, once FAIL has marked its changes kept or ROLLBACK has undone the open transaction; the
    /// undo of ABORT is the executor's, as for every other error.
    /// </summary>
    internal SqlException ErrorOf(SqlConflictResolution resolution, string message)
    {
        Outcome.KeepsChangesOnError = resolution == SqlConflictResolution.Fail;
        if (resolution == SqlConflictResolution.Rollback && Catalogue.Transaction.IsActive)
        {
            Catalogue.Transaction.RollbackOpenTransaction();
        }

        return new SqlException(message, PythonSqliteErrorClass.IntegrityError);
    }

    /// <summary>The table a statement changes.</summary>
    /// <exception cref="SqlException">
    /// <c>cannot modify v because it is a view</c>, once the view's SELECT has been found to compile (observed); or no table has
    /// the name.
    /// </exception>
    internal SqlTable RequireTable(SqlQualifiedName name)
    {
        RequireViewCompiles(name);
        return Catalogue.RequireTable(InSchema(name));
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
        ITableSource bound = binder.Bind(with, Select, null);
        return new SqlStatementContext(this, new SqlSelectExecutor(Select.Environment with { Tables = bound }), InheritedConflict, TriggerRow);
    }

    /// <summary>
    /// The same context for the expressions of an UPDATE or DO UPDATE that are evaluated between the rows it writes: its subqueries that read nothing outside
    /// themselves run once (<see cref="SqlKeptSubqueries"/>).
    /// </summary>
    internal SqlStatementContext KeepingSubqueries()
    {
        SqlSelectEnvironment environment = SqlTablesAndViews.In(Catalogue, Select.Environment with { Subqueries = new SqlKeptSubqueries() });
        return new SqlStatementContext(this, new SqlSelectExecutor(InOneSchema(environment, environment.UnqualifiedSchema)), InheritedConflict, TriggerRow);
    }

    private static SqlSelectEnvironment InOneSchema(SqlSelectEnvironment environment, string? schema) =>
        environment with { Tables = schema is null ? environment.Tables : new SqlTablesOfOneSchema(environment.Tables, schema), UnqualifiedSchema = schema };

    private SqlQualifiedName InSchema(SqlQualifiedName name) =>
        name.Schema is null && Select.Environment.UnqualifiedSchema is string schema ? name with { Schema = schema } : name;

    private void RequireViewCompiles(SqlQualifiedName name)
    {
        if (FindTableOrView(name) is SqlView view)
        {
            SqlTablesAndViews.RequireCompiles(Catalogue, Select.Environment, view);
        }
    }
}
