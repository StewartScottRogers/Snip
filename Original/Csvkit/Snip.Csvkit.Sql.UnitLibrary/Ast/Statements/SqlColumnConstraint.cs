namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>One constraint of a column definition (sqlite.org <c>lang_createtable.html</c>, <c>syntax/column-constraint.html</c>).</summary>
/// <param name="Name">The <c>CONSTRAINT name</c> before it, without quotes, or null.</param>
public abstract record SqlColumnConstraint(string? Name);
