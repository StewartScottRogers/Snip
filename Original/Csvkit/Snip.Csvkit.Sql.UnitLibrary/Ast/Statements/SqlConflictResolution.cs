namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>The conflict resolution algorithms of <c>ON CONFLICT</c> and <c>INSERT OR</c> (sqlite.org <c>lang_conflict.html</c>).</summary>
public enum SqlConflictResolution
{
    /// <summary><c>ROLLBACK</c>.</summary>
    Rollback,

    /// <summary><c>ABORT</c>, the default.</summary>
    Abort,

    /// <summary><c>FAIL</c>.</summary>
    Fail,

    /// <summary><c>IGNORE</c>.</summary>
    Ignore,

    /// <summary><c>REPLACE</c>.</summary>
    Replace,
}
