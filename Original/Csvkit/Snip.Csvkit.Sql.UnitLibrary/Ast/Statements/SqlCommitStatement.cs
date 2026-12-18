namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>COMMIT [TRANSACTION]</c> or <c>END [TRANSACTION]</c> (sqlite.org <c>lang_transaction.html</c>).</summary>
public sealed record SqlCommitStatement : SqlStatement;
