using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>One term of an index or of a UNIQUE or PRIMARY KEY constraint.</summary>
/// <param name="Expression">The term without its COLLATE.</param>
/// <param name="Collation">The term's collation: its COLLATE, else the column's, else BINARY.</param>
/// <param name="ColumnIndex">The table column the term is, or null for an expression.</param>
/// <param name="Direction">Ascending, or descending for DESC.</param>
internal sealed record SqlIndexPart(SqlExpression Expression, SqlCollation Collation, int? ColumnIndex, SqlSortDirection Direction);
