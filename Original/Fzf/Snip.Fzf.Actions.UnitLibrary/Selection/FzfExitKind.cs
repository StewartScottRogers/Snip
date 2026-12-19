namespace Snip.Fzf.Actions.Selection;

/// <summary>How an accept or abort action ends fzf 0.76.0's finder (<c>reqClose</c>, <c>reqPrintQuery</c>, <c>reqQuit</c> in <c>src/terminal.go</c>).</summary>
public enum FzfExitKind
{
    /// <summary>Accepted with items to print: exit code 0.</summary>
    Accepted,

    /// <summary>Accepted with nothing marked and nothing under the cursor: nothing printed but the query and key lines, exit code 1.</summary>
    NoMatch,

    /// <summary><c>accept-or-print-query</c> with nothing to accept: the query alone is printed, exit code 0.</summary>
    PrintQuery,

    /// <summary><c>abort</c>, or <c>cancel</c> and <c>close</c> with nothing left to undo: nothing printed, exit code 130.</summary>
    Aborted,
}
