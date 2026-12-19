namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>FOREIGN KEY (columns) REFERENCES ...</c> on a table.</summary>
/// <param name="Name">The constraint's name, or null.</param>
/// <param name="Columns">The child key's column names.</param>
/// <param name="References">The parent table and key.</param>
public sealed record SqlForeignKeyTableConstraint(string? Name, SqlList<string> Columns, SqlForeignKeyReference References) : SqlTableConstraint(Name);
