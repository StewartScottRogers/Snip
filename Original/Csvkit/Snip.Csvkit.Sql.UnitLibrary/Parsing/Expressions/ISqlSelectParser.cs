using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// Parses the SELECT of a subquery for the expression parser: <c>(SELECT ...)</c>, <c>EXISTS (SELECT ...)</c> and
/// <c>IN (SELECT ...)</c>. The SELECT parser implements it, so expressions and SELECTs parse each other without either
/// project folder depending on the other's files.
/// </summary>
public interface ISqlSelectParser
{
    /// <summary>
    /// Parses a SELECT starting at the cursor's current token (<c>SELECT</c>, <c>VALUES</c> or <c>WITH</c>) and leaves
    /// the cursor on the token after it: the subquery's closing parenthesis.
    /// </summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The SELECT.</returns>
    /// <exception cref="SqlException">The SELECT is malformed: SQLite's error text.</exception>
    SqlSelectStatement ParseSelect(SqlTokenCursor cursor);
}
