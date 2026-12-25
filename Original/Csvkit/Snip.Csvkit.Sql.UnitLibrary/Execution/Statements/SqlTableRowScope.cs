using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// One row of one table as an UPDATE's or DELETE's WHERE and SET, a CHECK, or an index expression read it. A name is a
/// column of the table, written bare, after the table's alias (else its name), or after its schema too; else
/// <c>rowid</c>, <c>oid</c> or <c>_rowid_</c> when no column takes that name (<c>lang_createtable.html</c> 3.5).
/// Subqueries run through the SELECT executor with this row as their outer row. With no row, every name resolves to
/// NULL, so names can be checked before any row is read.
/// </summary>
internal sealed class SqlTableRowScope(SqlStatementContext context, SqlTable table, string? alias, long rowId, SqlValue[]? row)
    : ISqlEvaluationScope
{
    private bool wasRead;

    /// <summary>Whether the rowid's names resolve; an index's terms may not name it (observed: <c>no such column: rowid</c>).</summary>
    internal bool ReadsRowId { get; init; } = true;

    /// <summary>Whether <c>schema.table.column</c> reaches the row; RETURNING and <c>excluded</c> allow no schema (observed).</summary>
    internal bool AnswersToSchema { get; init; } = true;

    /// <summary>Whether a column's name alone reaches the row; a trigger's must be written <c>old.a</c> or <c>new.a</c> (observed).</summary>
    internal bool AnswersToBareNames { get; init; } = true;

    /// <summary>What keeps the rows of the subqueries that do not read this row, or null when each runs every time.</summary>
    internal SqlKeptSubqueries? KeptSubqueries { get; init; }

    /// <inheritdoc/>
    public string? DeterministicPlace { get; init; }

    /// <summary>
    /// Where a name this row does not have resolves, such as an upsert's <c>excluded</c> row; else, in a trigger, the row that
    /// fired it, or null.
    /// </summary>
    internal ISqlEvaluationScope? Outer { get => field ?? context.TriggerRow; init; }

    /// <inheritdoc/>
    public DateTimeOffset StatementTime => context.Select.Environment.StatementTime;

    /// <inheritdoc/>
    public bool TryResolveColumn(SqlColumnExpression column, [NotNullWhen(true)] out SqlColumnBinding? binding)
    {
        ArgumentNullException.ThrowIfNull(column);
        binding = Qualifies(column) ? Bind(column.Name) : null;
        wasRead |= binding is not null;
        return binding is not null || (Outer is not null && Outer.TryResolveColumn(column, out binding));
    }

    /// <inheritdoc/>
    public SqlValue BindParameter(SqlParameterExpression parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        return context.Select.Environment.Parameters.TryGetValue(parameter.Name, out SqlValue? value) ? value : SqlValue.Null;
    }

    /// <inheritdoc/>
    public SqlSubqueryResult RunSubquery(SqlSelectStatement select) => RowsOf(select, select);

    /// <inheritdoc/>
    public SqlSubqueryResult ReadTable(SqlInTableExpression expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        SqlTableSource source = expression.Arguments is null
            ? new SqlTableReference(expression.Table, null)
            : new SqlTableFunctionSource(expression.Table, expression.Arguments, null);
        SqlSelectCore everyColumn = new(false, [new SqlStarResultColumn(null)], source, null, [], null);
        return RowsOf(expression, new SqlSelectStatement([], everyColumn, [], null, null));
    }

    /// <inheritdoc/>
    public SqlValue ResolveAggregate(SqlFunctionCallExpression call)
    {
        ArgumentNullException.ThrowIfNull(call);
        throw new SqlException($"misuse of aggregate function {call.Name}()");
    }

    private SqlSubqueryResult RowsOf(object subquery, SqlSelectStatement select)
    {
        return KeptSubqueries is null ? Run().Result : KeptSubqueries.RowsOf(subquery, Run);

        (SqlSubqueryResult Result, bool ReadsRow) Run()
        {
            wasRead = false;
            return (context.Select.Execute(select, this).ToSubqueryResult(), wasRead);
        }
    }

    private SqlColumnBinding? Bind(string name)
    {
        int index = table.FindColumn(name);
        if (index >= 0)
        {
            SqlColumnSchema schema = table.Columns[index];
            return new SqlColumnBinding(row is null ? SqlValue.Null : table.ValueIn(row, index), schema.Affinity, schema.Collation);
        }

        return ReadsRowId && !table.IsViewRows && table.IsRowIdName(name) ? BindRowId() : null;
    }

    private SqlColumnBinding BindRowId() =>
        new(row is null ? SqlValue.Null : SqlValue.FromInteger(rowId), SqlAffinity.Integer, SqlCollations.Binary);

    private bool Qualifies(SqlColumnExpression column) =>
        (column.Schema is null || (AnswersToSchema && SqlNameComparer.Instance.Equals(column.Schema, table.Schema)))
        && (column.Table is null ? AnswersToBareNames : SqlNameComparer.Instance.Equals(column.Table, alias ?? table.Name));
}
