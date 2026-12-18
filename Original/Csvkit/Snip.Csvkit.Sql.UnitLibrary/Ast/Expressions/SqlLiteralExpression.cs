namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>A literal value (sqlite.org <c>lang_expr.html</c> section 3).</summary>
/// <param name="Kind">What kind of literal it is.</param>
/// <param name="Value">
/// The literal's token value: a number without its digit separators (<c>1_000</c> is <c>1000</c>; a hexadecimal one
/// keeps its <c>0x</c>), a string without its quotes, a BLOB's hexadecimal digits, or the keyword in upper case. Whether
/// a number fits 64 bits is the evaluator's question.
/// </param>
public sealed record SqlLiteralExpression(SqlLiteralKind Kind, string Value) : SqlExpression;
