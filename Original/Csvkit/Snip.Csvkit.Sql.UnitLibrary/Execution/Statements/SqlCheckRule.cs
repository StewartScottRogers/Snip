using Snip.Csvkit.Sql.Ast;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A CHECK constraint of a table.</summary>
/// <param name="Label">What <c>CHECK constraint failed: label</c> names it by: its name, else its condition as written.</param>
/// <param name="Condition">The condition; a row fails it only when it is false, not NULL (<c>lang_createtable.html</c> 3.7).</param>
internal sealed record SqlCheckRule(string Label, SqlExpression Condition);
