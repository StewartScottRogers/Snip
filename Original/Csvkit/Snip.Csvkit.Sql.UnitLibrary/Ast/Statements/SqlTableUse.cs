namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>One place in a SELECT that reads a table or view.</summary>
/// <param name="Name">The name as written.</param>
/// <param name="EnclosingHeight">The heights, added up, of the expressions whose subqueries it stands in; 0 for the SELECT's own FROM.</param>
public sealed record SqlTableUse(SqlQualifiedName Name, int EnclosingHeight);
