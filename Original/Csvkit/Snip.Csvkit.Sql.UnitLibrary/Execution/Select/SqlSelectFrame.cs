using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// One row of a select core as its expressions see it: the FROM clause's columns, then (in WHERE, ON and ORDER BY) the
/// result columns' aliases, then the row of the statement it is a subquery of. A grouping stage makes one frame per
/// group with <see cref="WithAggregates"/>.
/// </summary>
public sealed class SqlSelectFrame : ISqlEvaluationScope
{
    private readonly SqlValue[] row;
    private readonly Func<SqlFunctionCallExpression, SqlValue>? aggregates;

    internal SqlSelectFrame(SqlFrameContext context, SqlValue[] row, Func<SqlFunctionCallExpression, SqlValue>? aggregates = null)
    {
        Context = context;
        this.row = row;
        this.aggregates = aggregates;
    }

    /// <inheritdoc/>
    public DateTimeOffset StatementTime => Context.Executor.Environment.StatementTime;

    /// <summary>What the frame resolves names against.</summary>
    internal SqlFrameContext Context { get; }

    /// <summary>The row: every source's values side by side.</summary>
    internal SqlValue[] Row => row;

    /// <summary>The same row with each aggregate call's value for its group.</summary>
    /// <param name="resolve">Gives an aggregate call's value.</param>
    /// <returns>The frame.</returns>
    public SqlSelectFrame WithAggregates(Func<SqlFunctionCallExpression, SqlValue> resolve)
    {
        ArgumentNullException.ThrowIfNull(resolve);
        return new SqlSelectFrame(Context, row, resolve);
    }

    /// <summary>The same row resolved against another context.</summary>
    internal SqlSelectFrame In(SqlFrameContext context) => new(context, row, aggregates);

    /// <inheritdoc/>
    public bool TryResolveColumn(SqlColumnExpression column, [NotNullWhen(true)] out SqlColumnBinding? binding)
    {
        ArgumentNullException.ThrowIfNull(column);
        SqlBoundColumn? bound = Context.Relation.Find(column);
        if (bound is not null)
        {
            SqlValue value = Context.ResolvesOnly ? SqlValue.Null : bound.ValueIn(row);
            binding = new SqlColumnBinding(value, bound.Column.Affinity, bound.Column.Collation);
            return true;
        }

        SqlAlias? alias = FindAlias(column);
        if (alias is not null)
        {
            binding = BindAlias(alias);
            return true;
        }

        return TryResolveOutside(column, out binding);
    }

    /// <summary>The place in the row that a name reads, as <see cref="SqlKeyLookup"/> asks for it in a FROM clause of one table.</summary>
    internal int? PlaceOf(SqlColumnExpression column) =>
        Context.Relation.Find(column)?.Slots[0] ?? (FindAlias(column) is null ? null : SqlKeyLookup.OtherOfRow);

    /// <inheritdoc/>
    public SqlValue BindParameter(SqlParameterExpression parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        return Context.Executor.Environment.Parameters.TryGetValue(parameter.Name, out SqlValue? value) ? value : SqlValue.Null;
    }

    /// <inheritdoc/>
    public SqlSubqueryResult RunSubquery(SqlSelectStatement select) => Context.Executor.RunSubquery(select, this);

    /// <inheritdoc/>
    public SqlSubqueryResult ReadTable(SqlInTableExpression expression) => Context.Executor.ReadTable(expression, this);

    /// <inheritdoc/>
    /// <exception cref="SqlException">
    /// The frame belongs to no group: <c>misuse of aggregate function name()</c> (observed, sqlite3 3.50.4).
    /// </exception>
    public SqlValue ResolveAggregate(SqlFunctionCallExpression call)
    {
        ArgumentNullException.ThrowIfNull(call);
        return aggregates is not null ? aggregates(call) : throw new SqlException($"misuse of aggregate function {call.Name}()");
    }

    private bool TryResolveOutside(SqlColumnExpression column, [NotNullWhen(true)] out SqlColumnBinding? binding)
    {
        binding = null;
        if (Context.Outer is null || !Context.Outer.TryResolveColumn(column, out binding))
        {
            return false;
        }

        if (!binding.IsOfTriggerRow)
        {
            Context.OuterRead?.Invoke();
        }

        return true;
    }

    private SqlAlias? FindAlias(SqlColumnExpression column) =>
        column is { Schema: null, Table: null }
            ? Context.Aliases?.FirstOrDefault(alias => SqlNames.Match(alias.Name, column.Name))
            : null;

    // An alias reads as its expression in the same row, which reaches no alias itself.
    private SqlColumnBinding BindAlias(SqlAlias alias)
    {
        if (Context.ResolvesOnly)
        {
            return new SqlColumnBinding(SqlValue.Null, SqlAffinity.None, SqlCollations.Binary);
        }

        SqlOperand operand = Context.Executor.Evaluator.EvaluateOperand(alias.Expression, In(Context with { Aliases = null }));
        return new SqlColumnBinding(operand.Value, operand.Affinity, operand.ColumnCollation ?? SqlCollations.Binary);
    }
}
