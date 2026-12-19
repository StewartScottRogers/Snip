namespace Snip.Fzf.Options.Typed.Sizes;

/// <summary>Where <c>--tmux</c> or <c>--popup</c> opens its window.</summary>
public enum FzfPopupPosition
{
    /// <summary><c>center</c>, the default.</summary>
    Center,

    /// <summary><c>top</c> or <c>up</c>.</summary>
    Up,

    /// <summary><c>bottom</c> or <c>down</c>.</summary>
    Down,

    /// <summary><c>left</c>.</summary>
    Left,

    /// <summary><c>right</c>.</summary>
    Right,
}
