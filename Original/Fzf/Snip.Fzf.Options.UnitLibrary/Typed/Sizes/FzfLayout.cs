namespace Snip.Fzf.Options.Typed.Sizes;

/// <summary>fzf 0.76.0's <c>--layout</c>, also set by <c>--reverse</c> and <c>--no-reverse</c>.</summary>
public enum FzfLayout
{
    /// <summary><c>default</c>: the input at the bottom, the list growing upwards.</summary>
    Default,

    /// <summary><c>reverse</c>: the input at the top, the list growing downwards.</summary>
    Reverse,

    /// <summary><c>reverse-list</c>: the input at the bottom, the list growing downwards.</summary>
    ReverseList,
}
