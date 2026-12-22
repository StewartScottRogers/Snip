using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// Refuses SQL that nests too deeply while one text is parsed (ADR-0178). SQLite's limit is an expression tree of 1000
/// (<c>limits.html</c>, "Maximum Depth Of An Expression Tree"), counted as observed from the sqlite3 3.50.4 shell: the
/// height of an expression plus that of each expression enclosing the subquery it stands in. Parentheses, unary <c>+</c>,
/// COLLATE and subqueries in FROM cost SQLite nothing there, so <see cref="MaximumLevels"/>, this library's own, bounds
/// them: with it every recursion over a parsed tree fits <see cref="SqlDeepStack"/>.
/// </summary>
internal sealed class SqlNestingLimits
{
    /// <summary>SQLite's default <c>SQLITE_MAX_EXPR_DEPTH</c>.</summary>
    internal const int MaximumTreeDepth = 1000;

    /// <summary>The most levels of any kind that may be open at once, or build on one another.</summary>
    internal const int MaximumLevels = 2_500;

    private static readonly SqlNesting Nothing = new(Height: 0, Enclosed: 0, Levels: 0, IsConstant: true);

    private static readonly SqlNesting Leaf = new(Height: 1, Enclosed: 0, Levels: 1, IsConstant: true);

    private readonly Dictionary<object, SqlNesting> measured = new(ReferenceEqualityComparer.Instance);

    private readonly Stack<Scope> scopes = new([new Scope()]);

    private int openLevels;

    /// <summary>Opens a level the parser recurses into; <see cref="Close"/> ends it.</summary>
    /// <exception cref="SqlException">Too many are open: <c>parser stack overflow</c>.</exception>
    internal void Open() => RequireLevels(++openLevels);

    /// <summary>Closes the level opened last.</summary>
    internal void Close() => openLevels--;

    /// <summary>Opens a level for a SELECT, whose expressions are measured apart from the statement around it.</summary>
    internal void OpenSelect()
    {
        Open();
        scopes.Push(new Scope());
    }

    /// <summary>Closes a SELECT's level and measures it.</summary>
    /// <returns><paramref name="select"/>.</returns>
    internal SqlSelectStatement CloseSelect(SqlSelectStatement select)
    {
        SqlNesting limit = NestingAbove(new[] { select.Limit, select.Offset }.OfType<SqlExpression>());
        scopes.Peek().Include(limit);
        RequireTreeDepth(limit.TreeDepth);
        Scope scope = scopes.Pop();
        Close();
        int height = SqlSelectExpressions.Of(select).Select(HeightOf).Append(select.Limit is null ? 0 : limit.Height).Max();
        SqlNesting nesting = new(height, scope.TreeDepth, scope.Levels + 1, IsConstant: false);
        RequireLevels(nesting.Levels);
        measured[select] = nesting;
        scopes.Peek().Include(nesting with { Height = 0, Levels = 0 });
        return select;
    }

    /// <summary>Counts a join or compound operator, which holds everything before it one level deeper.</summary>
    internal void AddLevel() => AddLevels(1);

    /// <summary>Counts a subquery in FROM. One in an expression is counted when the expression is measured.</summary>
    internal void IncludeLevelsOf(SqlSelectStatement select) => scopes.Peek().Include(NestingOf(select) with { Height = 0, Enclosed = 0 });

    /// <summary>Counts a common table expression's levels, since each may read the one before it.</summary>
    internal void AddLevelsOf(SqlSelectStatement select) => AddLevels(NestingOf(select).Levels);

    /// <summary>Measures an expression whose parts are measured already.</summary>
    /// <returns><paramref name="expression"/>.</returns>
    /// <exception cref="SqlException"><c>Expression tree is too large (maximum depth 1000)</c>, or <c>parser stack overflow</c>.</exception>
    internal TExpression Measure<TExpression>(TExpression expression)
        where TExpression : SqlExpression
    {
        SqlNesting[] parts = [Nothing, .. SqlExpressionParts.Of(expression).Select(NestingOf)];
        SqlNesting nesting = new(
            SqlExpressionParts.AddedHeight(expression) + CountedHeight(expression),
            parts.Max(part => part.Enclosed),
            parts.Max(part => part.Levels) + 1,
            parts.All(part => part.IsConstant));
        RequireTreeDepth(nesting.TreeDepth);
        RequireLevels(nesting.Levels);
        measured[expression] = nesting;
        scopes.Peek().Include(nesting);
        return expression;
    }

    /// <summary>How deep a SELECT already closed nests, everything inside it counted.</summary>
    internal int LevelsOf(SqlSelectStatement select) => NestingOf(select).Levels;

    /// <summary>The height of an expression's tree as SQLite counts it; 1 for a column or literal.</summary>
    internal int HeightOf(object part) => NestingOf(part).Height;

    /// <summary>Holds a tree to SQLite's limit.</summary>
    /// <exception cref="SqlException"><c>Expression tree is too large (maximum depth 1000)</c>.</exception>
    internal static void RequireTreeDepth(int depth)
    {
        if (depth > MaximumTreeDepth)
        {
            throw new SqlException("Expression tree is too large (maximum depth 1000)");
        }
    }

    /// <summary>Holds a recursion to this library's own limit.</summary>
    /// <exception cref="SqlException"><c>parser stack overflow</c>.</exception>
    internal static void RequireLevels(int levels)
    {
        if (levels > MaximumLevels)
        {
            throw new SqlException("parser stack overflow");
        }
    }

    // x IN (y) with a constant y is x = +y, and its unary + counts here, unlike a written one (observed).
    private int CountedHeight(SqlExpression expression) =>
        expression is SqlInListExpression { Values: [SqlExpression only] } membership && NestingOf(only).IsConstant
            ? Math.Max(HeightOf(membership.Operand), HeightOf(only) + 1)
            : SqlExpressionParts.CountedIn(expression).Select(HeightOf).DefaultIfEmpty(0).Max();

    private SqlNesting NestingOf(object part) =>
        measured.TryGetValue(part, out SqlNesting nesting) ? nesting : Leaf with { IsConstant = part is not SqlColumnExpression };

    // LIMIT and OFFSET stand under one node of their own (observed: a chain in a subquery's LIMIT may be one shorter).
    private SqlNesting NestingAbove(IEnumerable<SqlExpression> limits)
    {
        SqlNesting[] parts = [Nothing, .. limits.Select(NestingOf)];
        return Nothing with { Height = parts.Max(part => part.Height) + 1, Enclosed = parts.Max(part => part.Enclosed) };
    }

    private void AddLevels(int levels)
    {
        Scope scope = scopes.Peek();
        scope.Added += levels;
        RequireLevels(scope.Added);
    }

    /// <summary>What the expressions of one SELECT, or of the statement outside any, come to so far.</summary>
    private sealed class Scope
    {
        private int deepest = 1;

        internal int TreeDepth { get; private set; } = 1;

        internal int Added { get; set; }

        internal int Levels => deepest + Added;

        internal void Include(SqlNesting nesting)
        {
            TreeDepth = Math.Max(TreeDepth, nesting.TreeDepth);
            deepest = Math.Max(deepest, nesting.Levels);
        }
    }
}
