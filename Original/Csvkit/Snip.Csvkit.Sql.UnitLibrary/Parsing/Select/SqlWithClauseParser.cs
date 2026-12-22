using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Parsing.Select;

/// <summary>
/// Parses a <c>WITH</c> clause (sqlite.org <c>lang_with.html</c>): common table expressions
/// <c>name [(columns)] AS [[NOT] MATERIALIZED] (select)</c> separated by commas. <c>WITH RECURSIVE</c> is refused at
/// <c>RECURSIVE</c> (<see cref="SqlSubsetRefusals"/>), unless no name follows it, which is SQLite's syntax error at that
/// token (observed: after <c>WITH</c>, <c>RECURSIVE</c> is always the keyword, so <c>WITH recursive AS</c> is
/// <c>near "AS"</c>). A second table of the same name, ASCII case ignored, is
/// <c>duplicate WITH table name: &lt;the second name&gt;</c>, raised once that table's SELECT is read (observed).
/// </summary>
internal static class SqlWithClauseParser
{
    /// <summary>Parses the clause when the cursor is at <c>WITH</c>.</summary>
    /// <param name="expressions">The expression parser, on the shared cursor.</param>
    /// <returns>The common table expressions, in order, or empty when there is no WITH.</returns>
    /// <exception cref="SqlException">The clause is malformed or recursive: SQLite's error text.</exception>
    internal static SqlList<SqlCommonTableExpression> Parse(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        if (!cursor.TryTakeKeyword("WITH"))
        {
            return [];
        }

        RefuseRecursive(cursor);
        List<SqlCommonTableExpression> tables = [];
        HashSet<string> names = new(StringComparer.Ordinal);
        do
        {
            SqlCommonTableExpression table = ParseTable(expressions);
            if (!names.Add(SqlAsciiCase.ToLower(table.Name)))
            {
                throw new SqlException($"duplicate WITH table name: {table.Name}");
            }

            tables.Add(table);
        }
        while (cursor.TryTakeSymbol(","));

        return new SqlList<SqlCommonTableExpression>(tables);
    }

    private static void RefuseRecursive(SqlTokenCursor cursor)
    {
        if (!cursor.IsKeyword("RECURSIVE"))
        {
            return;
        }

        SqlToken recursive = cursor.Advance();
        if (!cursor.IsName && cursor.Current.Kind != SqlTokenKind.String)
        {
            throw cursor.SyntaxError();
        }

        throw SqlSubsetRefusals.At(recursive);
    }

    private static SqlCommonTableExpression ParseTable(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        string name = SqlTypeNameParser.TakeNameOrString(cursor);
        SqlList<string> columns = ParseColumns(cursor);
        cursor.ExpectKeyword("AS");
        SqlMaterialization materialization = ParseMaterialization(cursor);
        cursor.ExpectSymbol("(");
        SqlSelectStatement select = expressions.SelectParser.ParseSelect(cursor);
        cursor.ExpectSymbol(")");
        cursor.Nesting.AddLevelsOf(select);
        return new SqlCommonTableExpression(name, columns, materialization, select);
    }

    private static SqlList<string> ParseColumns(SqlTokenCursor cursor)
    {
        if (!cursor.TryTakeSymbol("("))
        {
            return [];
        }

        List<string> columns = [SqlTypeNameParser.TakeNameOrString(cursor)];
        while (cursor.TryTakeSymbol(","))
        {
            columns.Add(SqlTypeNameParser.TakeNameOrString(cursor));
        }

        cursor.ExpectSymbol(")");
        return new SqlList<string>(columns);
    }

    private static SqlMaterialization ParseMaterialization(SqlTokenCursor cursor)
    {
        if (cursor.TryTakeKeyword("MATERIALIZED"))
        {
            return SqlMaterialization.Materialized;
        }

        if (!cursor.TryTakeKeyword("NOT"))
        {
            return SqlMaterialization.Default;
        }

        cursor.ExpectKeyword("MATERIALIZED");
        return SqlMaterialization.NotMaterialized;
    }
}
