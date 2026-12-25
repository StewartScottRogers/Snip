using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>What a running statement leaves for the executor to read, shared by every context made for it.</summary>
internal sealed class SqlStatementOutcome
{
    /// <summary>
    /// Set by a conflict whose resolution is FAIL, which keeps the changes the statement made before it
    /// (<c>lang_conflict.html</c>); any other error undoes them.
    /// </summary>
    internal bool KeepsChangesOnError { get; set; }

    /// <summary>The triggers that are running, each fired by a statement of the one before it.</summary>
    internal HashSet<SqlTrigger> RunningTriggers { get; } = new(ReferenceEqualityComparer.Instance);

    /// <summary>The RETURNING clause's columns and rows, or null without one.</summary>
    internal SqlSelectResult? Returned { get; set; }
}
