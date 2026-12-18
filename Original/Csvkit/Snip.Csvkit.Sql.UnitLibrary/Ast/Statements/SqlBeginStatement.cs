namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>BEGIN [DEFERRED|IMMEDIATE|EXCLUSIVE] [TRANSACTION]</c> (sqlite.org <c>lang_transaction.html</c>).</summary>
/// <param name="Kind">The kind of transaction.</param>
public sealed record SqlBeginStatement(SqlTransactionKind Kind) : SqlStatement;
