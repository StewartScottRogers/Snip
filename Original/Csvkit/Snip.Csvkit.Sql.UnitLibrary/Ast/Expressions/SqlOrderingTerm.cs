namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>
/// One term of an <c>ORDER BY</c>, in a SELECT or inside an aggregate function's parentheses:
/// <c>expression [ASC|DESC] [NULLS FIRST|LAST]</c>. A <c>COLLATE</c> is part of the expression.
/// </summary>
/// <param name="Expression">The value sorted by.</param>
/// <param name="Direction">The direction.</param>
/// <param name="Nulls">Where NULLs go.</param>
public sealed record SqlOrderingTerm(SqlExpression Expression, SqlSortDirection Direction, SqlNullsOrder Nulls);
