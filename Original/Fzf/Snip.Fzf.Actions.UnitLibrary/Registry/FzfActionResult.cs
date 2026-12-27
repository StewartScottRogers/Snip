namespace Snip.Fzf.Actions.Registry;

/// <summary>What an action tells the dispatcher once it has run, as fzf 0.76.0's <c>doAction</c> returns true or false.</summary>
public enum FzfActionResult
{
    /// <summary>The next action of the list runs.</summary>
    Continue,

    /// <summary>
    /// The rest of the action list is skipped, and Snip raises none of the <c>change</c>, <c>backward-eof</c> and <c>multi</c>
    /// events of this round. fzf does the same only when it suspends (<c>ctrl-z</c>), where its <c>doAction</c> returns false. After an
    /// action that ends the finder, as <c>accept</c> and <c>abort</c> do, it still runs the first action bound to each of them.
    /// </summary>
    Stop,
}
