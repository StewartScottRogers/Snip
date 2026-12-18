using Snip.Csvkit.Sql.Ast;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>A result column's <c>AS</c> alias and the expression it names.</summary>
/// <param name="Name">The alias, without quotes.</param>
/// <param name="Expression">The expression.</param>
internal sealed record SqlAlias(string Name, SqlExpression Expression);
