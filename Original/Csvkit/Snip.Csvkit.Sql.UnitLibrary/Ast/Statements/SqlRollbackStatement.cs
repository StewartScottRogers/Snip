namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>ROLLBACK [TRANSACTION] [TO [SAVEPOINT] name]</c> (sqlite.org <c>lang_transaction.html</c>, <c>lang_savepoint.html</c>).</summary>
/// <param name="Savepoint">The savepoint rolled back to, without quotes, or null to roll back the whole transaction.</param>
public sealed record SqlRollbackStatement(string? Savepoint) : SqlStatement;
