namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>DROP TABLE|INDEX|VIEW|TRIGGER [IF EXISTS] name</c>.</summary>
/// <param name="Kind">What is dropped.</param>
/// <param name="IfExists">True for <c>IF EXISTS</c>.</param>
/// <param name="Name">The object's name.</param>
public sealed record SqlDropStatement(SqlDropObjectKind Kind, bool IfExists, SqlQualifiedName Name) : SqlStatement;
