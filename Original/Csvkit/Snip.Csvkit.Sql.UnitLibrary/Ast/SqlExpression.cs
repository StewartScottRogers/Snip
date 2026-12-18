namespace Snip.Csvkit.Sql.Ast;

/// <summary>
/// One node of an expression's syntax tree (sqlite.org <c>lang_expr.html</c>). Each kind of expression is a record of
/// its own in <c>Ast/Expressions</c>; records compare by value, so two parses of the same text are equal trees.
/// </summary>
public abstract record SqlExpression;
