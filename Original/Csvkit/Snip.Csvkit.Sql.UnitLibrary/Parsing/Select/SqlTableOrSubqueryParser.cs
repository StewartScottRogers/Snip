using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Select;

/// <summary>
/// Parses one source of a FROM clause (sqlite.org <c>syntax/table-or-subquery.html</c>): <c>[schema.]table [alias]</c>
/// with an optional <c>NOT INDEXED</c> (a planner hint that changes no result, so it is taken and dropped) or
/// <c>INDEXED BY index</c> (refused, <see cref="SqlSubsetRefusals"/>); a table-valued function
/// <c>[schema.]name(arguments) [alias]</c>; <c>(select) [alias]</c>; or a parenthesized join <c>(sources) [alias]</c>.
/// </summary>
internal static class SqlTableOrSubqueryParser
{
    /// <summary>Parses the source at the cursor.</summary>
    /// <param name="expressions">The expression parser, on the shared cursor.</param>
    /// <returns>The source.</returns>
    /// <exception cref="SqlException">The source is malformed: SQLite's error text.</exception>
    internal static SqlTableSource Parse(SqlExpressionParser expressions) =>
        expressions.Cursor.TryTakeSymbol("(") ? ParseParenthesized(expressions) : ParseNamed(expressions);

    /// <summary>
    /// After <c>(</c>: a subquery, or a parenthesized join. An alias on a parenthesized single source replaces that
    /// source's own (observed: <c>((SELECT 1 x) a) b</c> answers to <c>b</c>, not <c>a</c>). An alias on a parenthesized
    /// join has no node of its own, so the join is wrapped as <c>(SELECT * FROM join) AS alias</c>.
    /// </summary>
    private static SqlTableSource ParseParenthesized(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        if (SqlPrimaryParser.IsSelectStart(cursor))
        {
            SqlSelectStatement select = expressions.SelectParser.ParseSelect(cursor);
            cursor.Nesting.IncludeLevelsOf(select);
            cursor.ExpectSymbol(")");
            return new SqlSubquerySource(select, SqlAliasParser.TryParse(cursor));
        }

        cursor.Nesting.Open();
        SqlTableSource inner = SqlFromClauseParser.Parse(expressions);
        cursor.Nesting.Close();
        cursor.ExpectSymbol(")");
        string? alias = SqlAliasParser.TryParse(cursor);
        cursor.Nesting.AddLevel();
        return alias is null ? inner : Realias(inner, alias);
    }

    private static SqlTableSource Realias(SqlTableSource inner, string alias) => inner switch
    {
        SqlTableReference table => table with { Alias = alias },
        SqlTableFunctionSource function => function with { Alias = alias },
        SqlSubquerySource subquery => subquery with { Alias = alias },
        _ => new SqlSubquerySource(SelectAllFrom(inner), alias),
    };

    private static SqlSelectStatement SelectAllFrom(SqlTableSource source) =>
        new([], new SqlSelectCore(false, [new SqlStarResultColumn(null)], source, null, [], null), [], null, null);

    private static SqlTableSource ParseNamed(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        string first = SqlTypeNameParser.TakeNameOrString(cursor);
        SqlQualifiedName name = cursor.TryTakeSymbol(".")
            ? new SqlQualifiedName(first, SqlTypeNameParser.TakeNameOrString(cursor))
            : new SqlQualifiedName(null, first);
        if (cursor.TryTakeSymbol("("))
        {
            SqlList<SqlExpression> arguments = cursor.IsSymbol(")") ? [] : expressions.ParseExpressionList();
            cursor.ExpectSymbol(")");
            return new SqlTableFunctionSource(name, arguments, SqlAliasParser.TryParse(cursor));
        }

        SqlTableReference table = new(name, SqlAliasParser.TryParse(cursor));
        ParseIndexHint(cursor);
        return table;
    }

    /// <summary>
    /// <c>NOT INDEXED</c> is taken (a NOT after a table wants INDEXED: <c>FROM t NOT x</c> is <c>near "x"</c>, observed);
    /// <c>INDEXED BY name</c> is read in full, then refused at <c>INDEXED</c>.
    /// </summary>
    private static void ParseIndexHint(SqlTokenCursor cursor)
    {
        if (cursor.TryTakeKeyword("NOT"))
        {
            cursor.ExpectKeyword("INDEXED");
            return;
        }

        if (!cursor.IsKeyword("INDEXED"))
        {
            return;
        }

        SqlToken indexed = cursor.Advance();
        cursor.ExpectKeyword("BY");
        cursor.TakeName();
        throw SqlSubsetRefusals.At(indexed);
    }
}
