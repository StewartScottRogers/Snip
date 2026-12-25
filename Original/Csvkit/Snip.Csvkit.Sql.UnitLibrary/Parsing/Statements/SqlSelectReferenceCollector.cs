using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// Walks a view's parsed SELECT for what it reads (<see cref="SqlSelectReferences"/>) and refuses a parameter in it, and a
/// trigger for the tables it names. How
/// much an expression around a subquery adds to the depth of a view read there is observed, from the longest chains of
/// views the sqlite3 3.50.4 shell takes.
/// </summary>
internal sealed class SqlSelectReferenceCollector
{
    private readonly SqlNestingLimits nesting;
    private readonly List<SqlTableUse> read = [];
    private readonly List<SqlQualifiedName> named = [];
    private int treeDepth;
    private bool isRead = true;

    private SqlSelectReferenceCollector(SqlNestingLimits nesting)
    {
        this.nesting = nesting;
    }

    /// <summary>What a SELECT just parsed reads.</summary>
    /// <param name="select">The SELECT.</param>
    /// <param name="nesting">What measured it as it was parsed.</param>
    /// <exception cref="SqlException">It holds a parameter: <c>parameters are not allowed in views</c>.</exception>
    internal static SqlSelectReferences Of(SqlSelectStatement select, SqlNestingLimits nesting)
    {
        SqlSelectReferenceCollector collector = new(nesting);
        collector.VisitSelect(select, 0, null);
        return new SqlSelectReferences(new(collector.read), new(collector.named), collector.treeDepth, nesting.LevelsOf(select));
    }

    /// <summary>Every table, view and table-valued function that a SELECT or FROM clause of a trigger just parsed names.</summary>
    /// <param name="when">The trigger's WHEN clause, or null.</param>
    /// <param name="body">Its statements.</param>
    /// <param name="nesting">What measured them as they were parsed.</param>
    internal static SqlList<SqlQualifiedName> NamedIn(SqlExpression? when, IEnumerable<SqlStatement> body, SqlNestingLimits nesting)
    {
        SqlSelectReferenceCollector collector = new(nesting);
        CommonTableScope none = new([], null);
        collector.VisitRoots([when], 0, none);
        foreach (SqlStatement statement in body)
        {
            collector.VisitStatement(statement, none);
        }

        return new(collector.named);
    }

    private void VisitStatement(SqlStatement statement, CommonTableScope none)
    {
        switch (statement)
        {
            case SqlInsertStatement insert:
                VisitSelect(insert.Source!, 0, null);
                VisitRoots(insert.Upserts.SelectMany(ExpressionsOf), 0, none);
                break;
            case SqlUpdateStatement update:
                VisitSource(update.From, 0, none);
                VisitRoots([.. update.Assignments.Select(assignment => assignment.Value), update.Where], 0, none);
                break;
            case SqlDeleteStatement delete:
                VisitRoots([delete.Where], 0, none);
                break;
            default:
                VisitSelect((SqlSelectStatement)statement, 0, null);
                break;
        }
    }

    // A target's columns are held to an index's, which holds no subquery.
    private static IEnumerable<SqlExpression?> ExpressionsOf(SqlUpsertClause upsert) =>
        [.. (upsert.Updates ?? []).Select(assignment => assignment.Value), upsert.UpdateWhere];

    private void VisitSelect(SqlSelectStatement select, int enclosing, CommonTableScope? outer)
    {
        CommonTableScope scope = new([.. select.With.Select(expression => new CommonTable(expression))], outer);
        VisitBody(select.Body, enclosing, scope);
        VisitRoots([.. select.OrderBy.Select(term => term.Expression), select.Limit, select.Offset], enclosing, scope);
        VisitUnread(scope, enclosing);
    }

    private void VisitUnread(CommonTableScope scope, int enclosing)
    {
        bool wasRead = isRead;
        isRead = false;
        foreach (CommonTable table in scope.Tables)
        {
            VisitCommonTable(table, enclosing, scope);
        }

        isRead = wasRead;
    }

    private void VisitCommonTable(CommonTable table, int enclosing, CommonTableScope scope)
    {
        if (!table.IsVisited)
        {
            table.IsVisited = true;
            VisitSelect(table.Expression.Select, enclosing, scope);
        }
    }

    private void VisitBody(SqlSelectBody body, int enclosing, CommonTableScope scope)
    {
        switch (body)
        {
            case SqlCompoundSelect compound:
                VisitBody(compound.Left, enclosing, scope);
                VisitBody(compound.Right, enclosing, scope);
                break;
            case SqlSelectCore core:
                VisitSource(core.From, enclosing, scope);
                VisitRoots([.. core.Columns.OfType<SqlExpressionResultColumn>().Select(column => column.Expression), core.Where, .. core.GroupBy, core.Having], enclosing, scope);
                break;
            default:
                VisitRoots(((SqlValuesBody)body).Rows.SelectMany(row => row), enclosing, scope);
                break;
        }
    }

    private void VisitSource(SqlTableSource? source, int enclosing, CommonTableScope scope)
    {
        switch (source)
        {
            case SqlJoinSource join:
                VisitSource(join.Left, enclosing, scope);
                VisitSource(join.Right, enclosing, scope);
                VisitRoots([join.On], enclosing, scope);
                break;
            case SqlSubquerySource subquery:
                VisitSelect(subquery.Select, enclosing, scope);
                break;
            case SqlTableReference table:
                Use(table.Table, enclosing, scope);
                break;
            case SqlTableFunctionSource function:
                named.Add(function.Function);
                VisitRoots(function.Arguments, enclosing, scope);
                break;
        }
    }

    // An expression no other holds. One that is only a column or literal adds nothing (observed).
    private void VisitRoots(IEnumerable<SqlExpression?> expressions, int enclosing, CommonTableScope scope)
    {
        foreach (SqlExpression expression in expressions.OfType<SqlExpression>())
        {
            int height = nesting.HeightOf(expression);
            Note(height > 1 ? enclosing + height : 0);
            VisitInside(expression, enclosing + height, scope);
        }
    }

    private void VisitInside(SqlExpression expression, int enclosing, CommonTableScope scope)
    {
        if (expression is SqlParameterExpression)
        {
            throw new SqlException("parameters are not allowed in views");
        }

        foreach (object part in SqlExpressionParts.Of(expression))
        {
            if (part is SqlSelectStatement select)
            {
                VisitSelect(select, enclosing, scope);
            }
            else
            {
                VisitInside((SqlExpression)part, enclosing, scope);
            }
        }

        if (expression is SqlInTableExpression membership)
        {
            VisitInTable(membership, enclosing, scope);
        }
    }

    // x IN t reads one level deeper than x IN (SELECT a FROM t) (observed).
    private void VisitInTable(SqlInTableExpression membership, int enclosing, CommonTableScope scope)
    {
        if (membership.Arguments is not null)
        {
            named.Add(membership.Table);
            return;
        }

        Note(enclosing + 1);
        Use(membership.Table, enclosing, scope);
    }

    private void Use(SqlQualifiedName name, int enclosing, CommonTableScope scope)
    {
        if (name.Schema is null && scope.Find(name.Name) is (CommonTable table, CommonTableScope itsScope))
        {
            VisitCommonTable(table, enclosing, itsScope);
            return;
        }

        named.Add(name);
        if (isRead)
        {
            read.Add(new SqlTableUse(name, enclosing));
        }
    }

    private void Note(int depth) => treeDepth = Math.Max(treeDepth, depth);

    private sealed class CommonTable(SqlCommonTableExpression expression)
    {
        internal SqlCommonTableExpression Expression { get; } = expression;

        internal bool IsVisited { get; set; }
    }

    /// <summary>The common table expressions a SELECT sees: its own WITH clause's, then those around it.</summary>
    private sealed record CommonTableScope(CommonTable[] Tables, CommonTableScope? Outer)
    {
        internal (CommonTable Table, CommonTableScope Scope)? Find(string name)
        {
            for (CommonTableScope? scope = this; scope is not null; scope = scope.Outer)
            {
                if (Array.Find(scope.Tables, table => Storage.SqlAsciiCase.ToUpper(table.Expression.Name) == Storage.SqlAsciiCase.ToUpper(name)) is CommonTable found)
                {
                    return (found, scope);
                }
            }

            return null;
        }
    }
}
