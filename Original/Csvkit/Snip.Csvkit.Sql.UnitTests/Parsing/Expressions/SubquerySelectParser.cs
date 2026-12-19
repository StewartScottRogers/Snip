using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

/// <summary>
/// A stand-in for the SELECT parser, which is a later stage: it takes the first keyword (<c>SELECT</c>, <c>VALUES</c>
/// or <c>WITH</c>) and one expression, and gives <see cref="ExpressionTrees.Select"/> of that expression.
/// </summary>
internal sealed class SubquerySelectParser : ISqlSelectParser
{
    /// <inheritdoc/>
    public SqlSelectStatement ParseSelect(SqlTokenCursor cursor)
    {
        cursor.Advance();
        int start = cursor.Current.Offset;
        SqlExpressionParser parser = new(cursor, this);
        return ExpressionTrees.Select(parser.ParseExpression(), cursor.Slice(start, cursor.PreviousEnd));
    }
}
