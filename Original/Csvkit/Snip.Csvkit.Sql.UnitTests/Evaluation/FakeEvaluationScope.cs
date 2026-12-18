using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// A hand-written scope standing in for the SELECT executor. Columns are found by their name as written (<c>a</c>,
/// <c>t.a</c>); a subquery parsed by the test SELECT parser (<c>(SELECT expression)</c>) is found by its expression's
/// text, and a table on the right of IN by its name.
/// </summary>
internal sealed class FakeEvaluationScope : ISqlEvaluationScope
{
    public Dictionary<string, SqlColumnBinding> Columns { get; } = [];

    public Dictionary<string, SqlValue> Parameters { get; } = [];

    public Dictionary<string, SqlSubqueryResult> Subqueries { get; } = [];

    public Dictionary<string, SqlSubqueryResult> Tables { get; } = [];

    public Dictionary<string, SqlValue> Aggregates { get; } = [];

    public DateTimeOffset StatementTime { get; set; } = new(2026, 12, 18, 7, 9, 5, TimeSpan.FromHours(2));

    /// <summary>Adds a column of the row, BINARY unless a collation is given.</summary>
    public FakeEvaluationScope WithColumn(string name, SqlValue value, SqlAffinity affinity, SqlCollation? collation = null)
    {
        Columns[name] = new SqlColumnBinding(value, affinity, collation ?? SqlCollations.Binary);
        return this;
    }

    /// <summary>Adds a one-column subquery result for <c>(SELECT text)</c>.</summary>
    public FakeEvaluationScope WithSubquery(string text, SqlAffinity affinity, SqlCollation? collation, params SqlValue[] rows)
    {
        Subqueries[text] = new SqlSubqueryResult([new SqlSubqueryColumn(affinity, collation)], [.. rows.Select(value => (IReadOnlyList<SqlValue>)[value])]);
        return this;
    }

    public bool TryResolveColumn(SqlColumnExpression column, [NotNullWhen(true)] out SqlColumnBinding? binding)
    {
        string name = column.Table is null ? column.Name : column.Table + "." + column.Name;
        return Columns.TryGetValue(name, out binding);
    }

    public SqlValue BindParameter(SqlParameterExpression parameter) =>
        Parameters.TryGetValue(parameter.Name, out SqlValue? value) ? value : SqlValue.Null;

    public SqlSubqueryResult RunSubquery(SqlSelectStatement select)
    {
        SqlSelectCore core = (SqlSelectCore)select.Body;
        return Subqueries[((SqlExpressionResultColumn)core.Columns[0]).Text];
    }

    public SqlSubqueryResult ReadTable(SqlInTableExpression expression) => Tables[expression.Table.Name];

    public SqlValue ResolveAggregate(SqlFunctionCallExpression call) => Aggregates[call.Name];
}
