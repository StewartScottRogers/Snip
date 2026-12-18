using Snip.Csvkit.Sql.Ast.Expressions;

namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>
/// One column of an index, a PRIMARY KEY or UNIQUE table constraint, or an upsert target: an expression (usually a
/// column name; a <c>COLLATE</c> is part of it) and a direction (sqlite.org <c>syntax/indexed-column.html</c>).
/// </summary>
/// <param name="Expression">The column or expression.</param>
/// <param name="Direction">The direction.</param>
public sealed record SqlIndexedColumn(SqlExpression Expression, SqlSortDirection Direction);
