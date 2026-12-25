using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>
/// <c>RAISE(IGNORE)</c> or <c>RAISE(ROLLBACK|ABORT|FAIL, message)</c>, which only a trigger may hold (sqlite.org
/// <c>lang_createtrigger.html</c> section 6).
/// </summary>
/// <param name="Action">What it does to the statement that fired the trigger; never <see cref="SqlConflictResolution.Replace"/>.</param>
/// <param name="Message">The error's message, or null for IGNORE.</param>
public sealed record SqlRaiseExpression(SqlConflictResolution Action, SqlExpression? Message) : SqlExpression;
