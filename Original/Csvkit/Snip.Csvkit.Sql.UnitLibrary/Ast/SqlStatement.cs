namespace Snip.Csvkit.Sql.Ast;

/// <summary>
/// One SQL statement's syntax tree. Each kind of statement is a record of its own in <c>Ast/Statements</c>; records
/// compare by value, so two parses of the same text are equal trees.
/// </summary>
public abstract record SqlStatement;
