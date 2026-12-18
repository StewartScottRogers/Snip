namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>One assignment of an UPDATE or upsert: <c>column = value</c>, or <c>(a, b) = row-value</c>.</summary>
/// <param name="Columns">The column names assigned, one or more.</param>
/// <param name="Value">The value, a row value when several columns are assigned.</param>
public sealed record SqlAssignment(SqlList<string> Columns, SqlExpression Value);
