namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>The kinds of transaction <c>BEGIN</c> starts (sqlite.org <c>lang_transaction.html</c>).</summary>
public enum SqlTransactionKind
{
    /// <summary><c>DEFERRED</c>, the default.</summary>
    Deferred,

    /// <summary><c>IMMEDIATE</c>.</summary>
    Immediate,

    /// <summary><c>EXCLUSIVE</c>.</summary>
    Exclusive,
}
