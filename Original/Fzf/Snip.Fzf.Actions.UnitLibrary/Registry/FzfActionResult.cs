namespace Snip.Fzf.Actions.Registry;

/// <summary>What an action tells the dispatcher once it has run, as fzf 0.76.0's <c>doAction</c> returns true or false.</summary>
public enum FzfActionResult
{
    /// <summary>The next action of the list runs.</summary>
    Continue,

    /// <summary>
    /// The rest of the action list is skipped, and so are the <c>change</c>, <c>backward-eof</c> and <c>multi</c>
    /// events this round would have raised: fzf's <c>doAction</c> returning false, as <c>accept</c> and <c>abort</c> do.
    /// </summary>
    Stop,
}
