using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>Puts every row in one group whose aggregates are all its row count, as <c>count(*)</c> would be.</summary>
internal sealed class FakeGroupingStage : ISqlGroupingStage
{
    public IReadOnlyList<SqlSelectFrame> Group(SqlSelectCore core, IReadOnlyList<SqlOrderingTerm> orderBy, IReadOnlyList<SqlSelectFrame> rows, SqlSelectFrame emptyRow)
    {
        SqlSelectFrame representative = rows.Count > 0 ? rows[0] : emptyRow;
        return [representative.WithAggregates(_ => SqlValue.FromInteger(rows.Count))];
    }
}

/// <summary>Runs both sides of a compound select and keeps every row of each, as <c>UNION ALL</c> would.</summary>
internal sealed class FakeCompoundRunner : ISqlCompoundRunner
{
    public SqlSelectResult Run(SqlSelectStatement select, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        SqlCompoundSelect compound = (SqlCompoundSelect)select.Body;
        SqlSelectResult left = executor.ExecuteBody(compound.Left, outer);
        SqlSelectResult right = executor.ExecuteBody(compound.Right, outer);
        return new SqlSelectResult(left.Columns, [.. left.Rows, .. right.Rows]);
    }
}

/// <summary>Runs each common table expression once and serves its rows by name ahead of the tables outside.</summary>
internal sealed class FakeCommonTableBinder : ISqlCommonTableBinder
{
    public ITableSource Bind(SqlList<SqlCommonTableExpression> with, SqlSelectExecutor executor, ISqlEvaluationScope? outer)
    {
        Dictionary<string, SqlTableContents> tables = new(StringComparer.OrdinalIgnoreCase);
        foreach (SqlCommonTableExpression expression in with)
        {
            SqlSelectResult result = executor.Execute(expression.Select, outer);
            tables[expression.Name] = new SqlTableContents(
                [.. result.Columns.Select(column => new SqlTableColumn(column.Name, column.Affinity, column.FindCollation() ?? SqlCollations.Binary))],
                result.Rows);
        }

        return new LayeredTables(tables, executor.Environment.Tables);
    }

    private sealed class LayeredTables(Dictionary<string, SqlTableContents> first, ITableSource then) : ITableSource
    {
        public bool TryFindTable(SqlQualifiedName name, [NotNullWhen(true)] out SqlTableContents? table) =>
            first.TryGetValue(name.Name, out table) || then.TryFindTable(name, out table);
    }
}
