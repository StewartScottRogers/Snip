namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>One table constraint of a CREATE TABLE (sqlite.org <c>syntax/table-constraint.html</c>).</summary>
/// <param name="Name">The <c>CONSTRAINT name</c> before it, without quotes, or null.</param>
public abstract record SqlTableConstraint(string? Name);
