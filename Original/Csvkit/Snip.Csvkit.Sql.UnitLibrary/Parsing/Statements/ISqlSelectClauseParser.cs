using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// Parses a SELECT and the two SELECT clauses that INSERT, UPDATE and DELETE share with it: the <c>WITH</c> clause in
/// front of each (sqlite.org <c>lang_with.html</c>) and the <c>FROM</c> clause of <c>UPDATE ... FROM</c>
/// (<c>lang_update.html</c> section 2.2). The SELECT parser implements it, so the statement parser and the SELECT
/// parser share one reading of those clauses without either project folder depending on the other's files.
/// </summary>
public interface ISqlSelectClauseParser : ISqlSelectParser
{
    /// <summary>
    /// Parses <c>WITH [RECURSIVE] name [(columns)] AS [[NOT] MATERIALIZED] (select), ...</c> starting at the cursor's
    /// <c>WITH</c>, and leaves the cursor on the token after the last common table expression.
    /// </summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The common table expressions, in order.</returns>
    /// <exception cref="SqlException">The clause is malformed or outside the subset: SQLite's error text.</exception>
    SqlList<SqlCommonTableExpression> ParseWith(SqlTokenCursor cursor);

    /// <summary>
    /// Parses what follows <c>FROM</c> (the cursor is on the token after it): a list of tables or subqueries, or a join
    /// clause, and leaves the cursor on the token after it.
    /// </summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The source; joins nest to the left, and a comma is a cross join.</returns>
    /// <exception cref="SqlException">The clause is malformed: SQLite's error text.</exception>
    SqlTableSource ParseFrom(SqlTokenCursor cursor);
}
