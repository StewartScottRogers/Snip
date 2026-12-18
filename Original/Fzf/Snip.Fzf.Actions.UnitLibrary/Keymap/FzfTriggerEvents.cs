using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// The finder's own events that <c>--bind</c> takes as triggers in fzf 0.76.0. The finder raises them through
/// <see cref="FzfActionDispatcher"/>; <see cref="Change"/>, <see cref="BackwardEof"/> and <see cref="Multi"/> the
/// dispatcher raises itself after a key's actions. fzf 0.76.0 has no <c>any-key</c> and no <c>inactive-input</c>.
/// </summary>
public static class FzfTriggerEvents
{
    /// <summary><c>start</c>: once, when the finder starts.</summary>
    public static readonly FzfBindingTrigger Start = FzfBindingTrigger.Event("start");

    /// <summary><c>load</c>: when the input stream is complete and the first search over it is done.</summary>
    public static readonly FzfBindingTrigger Load = FzfBindingTrigger.Event("load");

    /// <summary><c>focus</c>: when the focused item changes.</summary>
    public static readonly FzfBindingTrigger Focus = FzfBindingTrigger.Event("focus");

    /// <summary><c>change</c>: after the actions of a round that changed the query.</summary>
    public static readonly FzfBindingTrigger Change = FzfBindingTrigger.Event("change");

    /// <summary><c>result</c>: when the result list is updated.</summary>
    public static readonly FzfBindingTrigger Result = FzfBindingTrigger.Event("result");

    /// <summary><c>result-final</c>: when the result list is updated and the input is complete.</summary>
    public static readonly FzfBindingTrigger ResultFinal = FzfBindingTrigger.Event("result-final");

    /// <summary><c>resize</c>: when the terminal size changes.</summary>
    public static readonly FzfBindingTrigger Resize = FzfBindingTrigger.Event("resize");

    /// <summary><c>one</c>: when exactly one item matches.</summary>
    public static readonly FzfBindingTrigger One = FzfBindingTrigger.Event("one");

    /// <summary><c>zero</c>: when no item matches.</summary>
    public static readonly FzfBindingTrigger Zero = FzfBindingTrigger.Event("zero");

    /// <summary><c>backward-eof</c>: after an action deleted backward on an empty query.</summary>
    public static readonly FzfBindingTrigger BackwardEof = FzfBindingTrigger.Event("backward-eof");

    /// <summary><c>jump</c>: when a jump label is chosen.</summary>
    public static readonly FzfBindingTrigger Jump = FzfBindingTrigger.Event("jump");

    /// <summary><c>jump-cancel</c>: when jump mode ends without a label.</summary>
    public static readonly FzfBindingTrigger JumpCancel = FzfBindingTrigger.Event("jump-cancel");

    /// <summary><c>click-header</c>: a click on the header.</summary>
    public static readonly FzfBindingTrigger ClickHeader = FzfBindingTrigger.Event("click-header");

    /// <summary><c>click-footer</c>: a click on the footer.</summary>
    public static readonly FzfBindingTrigger ClickFooter = FzfBindingTrigger.Event("click-footer");

    /// <summary><c>multi</c>: after the actions of a round that changed the marked items.</summary>
    public static readonly FzfBindingTrigger Multi = FzfBindingTrigger.Event("multi");
}
