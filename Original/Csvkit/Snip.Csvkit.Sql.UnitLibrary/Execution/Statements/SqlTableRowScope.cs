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
    /// <summary>Whether the rowid's names resolve; an index's terms may not name it (observed: <c>no such column: rowid</c>).</summary>
    internal bool ReadsRowId { get; init; } = true;

    /// <summary>Whether <c>schema.table.column</c> reaches the row; RETURNING and <c>excluded</c> allow no schema (observed).</summary>
    internal bool AnswersToSchema { get; init; } = true;

    /// <summary>Whether a column's name alone reaches the row; a trigger's must be written <c>old.a</c> or <c>new.a</c> (observed).</summary>
    internal bool AnswersToBareNames { get; init; } = true;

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
        return binding is not null || (Outer is not null && Outer.TryResolveColumn(column, out binding));
    }

    /// <summary>The position of the table's column that a name reads, the rowid's as <see cref="SqlTable.RowIdPlace"/>, or null for a name that is not the row's.</summary>
    internal int? PlaceOf(SqlColumnExpression column)
    {
        if (!Qualifies(column))
        {
            return null;
        }

        int index = table.FindColumn(column.Name);
        return index >= 0 ? index : HasRowId(column.Name) ? table.RowIdPlace : null;
    }

    /// <inheritdoc/>
    public SqlValue BindParameter(SqlParameterExpression parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        return context.Select.Environment.Parameters.TryGetValue(parameter.Name, out SqlValue? value) ? value : SqlValue.Null;
    }

    /// <inheritdoc/>
    public SqlSubqueryResult RunSubquery(SqlSelectStatement select) => context.Select.RunSubquery(select, this);

    /// <inheritdoc/>
    public SqlSubqueryResult ReadTable(SqlInTableExpression expression) => context.Select.ReadTable(expression, this);

    /// <inheritdoc/>
    public SqlValue ResolveAggregate(SqlFunctionCallExpression call)
    {
        ArgumentNullException.ThrowIfNull(call);
        throw new SqlException($"misuse of aggregate function {call.Name}()");
    }

    private SqlColumnBinding? Bind(string name)
    {
        int index = table.FindColumn(name);
        if (index >= 0)
        {
            SqlColumnSchema schema = table.Columns[index];
            return new SqlColumnBinding(row is null ? SqlValue.Null : table.ValueIn(row, index), schema.Affinity, schema.Collation) { IsOfTriggerRow = !AnswersToBareNames };
        }

        return HasRowId(name) ? BindRowId() : null;
    }

    private bool HasRowId(string name) => ReadsRowId && !table.IsViewRows && table.IsRowIdName(name);

    private SqlColumnBinding BindRowId() =>
        new(row is null ? SqlValue.Null : SqlValue.FromInteger(rowId), SqlAffinity.Integer, SqlCollations.Binary) { IsOfTriggerRow = !AnswersToBareNames };

    private bool Qualifies(SqlColumnExpression column) =>
        (column.Schema is null || (AnswersToSchema && SqlNameComparer.Instance.Equals(column.Schema, table.Schema)))
        && (column.Table is null ? AnswersToBareNames : SqlNameComparer.Instance.Equals(column.Table, alias ?? table.Name));
}
