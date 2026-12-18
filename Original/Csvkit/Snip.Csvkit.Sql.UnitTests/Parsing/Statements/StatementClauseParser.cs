using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;
using Snip.Csvkit.Sql.Parsing.Statements;
using Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// A stand-in for the SELECT parser, which another task writes: a SELECT is its first keyword and one expression
/// (<see cref="SubquerySelectParser"/>); a WITH clause is <c>WITH name AS (select), ...</c>; a FROM clause is one table name.
/// </summary>
internal sealed class StatementClauseParser : ISqlSelectClauseParser
{
    private readonly SubquerySelectParser selects = new();

    /// <inheritdoc/>
    public SqlSelectStatement ParseSelect(SqlTokenCursor cursor) => selects.ParseSelect(cursor);

    /// <inheritdoc/>
    public SqlList<SqlCommonTableExpression> ParseWith(SqlTokenCursor cursor)
    {
        cursor.ExpectKeyword("WITH");
        List<SqlCommonTableExpression> expressions = [];
        do
        {
            string name = cursor.TakeName();
            cursor.ExpectKeyword("AS");
            cursor.ExpectSymbol("(");
            expressions.Add(new SqlCommonTableExpression(name, [], SqlMaterialization.Default, ParseSelect(cursor)));
            cursor.ExpectSymbol(")");
        }
        while (cursor.TryTakeSymbol(","));

        return new SqlList<SqlCommonTableExpression>(expressions);
    }

    /// <inheritdoc/>
    public SqlTableSource ParseFrom(SqlTokenCursor cursor) => new SqlTableReference(new SqlQualifiedName(null, cursor.TakeName()), null);
}
