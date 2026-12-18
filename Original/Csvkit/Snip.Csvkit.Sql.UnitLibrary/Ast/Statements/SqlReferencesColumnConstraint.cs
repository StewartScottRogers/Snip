namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>REFERENCES table [(columns)]</c> on a column: a one-column foreign key.</summary>
/// <param name="Name">The constraint's name, or null.</param>
/// <param name="References">The parent table and key.</param>
public sealed record SqlReferencesColumnConstraint(string? Name, SqlForeignKeyReference References) : SqlColumnConstraint(Name);
