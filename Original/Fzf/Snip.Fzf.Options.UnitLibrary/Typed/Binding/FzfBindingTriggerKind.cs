namespace Snip.Fzf.Options.Typed.Binding;

/// <summary>What sets off a <c>--bind</c> binding or names an <c>--expect</c> key, as fzf 0.76.0 tells its events apart.</summary>
public enum FzfBindingTriggerKind
{
    /// <summary>A key chord or a mouse action the user makes: <c>ctrl-a</c>, <c>alt-j</c>, <c>enter</c>, <c>x</c>, <c>left-click</c>.</summary>
    Key,

    /// <summary>An event the finder raises itself: <c>start</c>, <c>load</c>, <c>focus</c>, <c>change</c>, <c>result</c> and the like.</summary>
    Event,

    /// <summary>A timer, <c>every(N)</c>, which fires every <see cref="FzfBindingTrigger.Interval"/>.</summary>
    Every,
}
