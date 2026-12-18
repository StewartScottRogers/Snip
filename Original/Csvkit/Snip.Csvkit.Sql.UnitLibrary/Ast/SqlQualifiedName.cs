namespace Snip.Csvkit.Sql.Ast;

/// <summary>The name of a table, index or other schema object, optionally qualified by its schema (<c>main.t</c>).</summary>
/// <param name="Schema">The schema name, such as <c>main</c> or <c>temp</c>, or null when the name is not qualified.</param>
/// <param name="Name">The object's name, without quotes.</param>
public sealed record SqlQualifiedName(string? Schema, string Name);
