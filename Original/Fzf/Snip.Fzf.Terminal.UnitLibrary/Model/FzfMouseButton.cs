namespace Snip.Fzf.Terminal.Model;

/// <summary>The mouse button or wheel direction of a <see cref="FzfMouseEvent"/>.</summary>
public enum FzfMouseButton
{
    /// <summary>No button: a release or a move.</summary>
    None,

    /// <summary>The left button (<c>left-click</c>, <c>double-click</c>).</summary>
    Left,

    /// <summary>The middle button. A press on an item runs the <c>right-click</c> binding, as in fzf 0.76.0 (measured).</summary>
    Middle,

    /// <summary>The right button (<c>right-click</c>).</summary>
    Right,

    /// <summary>The wheel turned up (<c>scroll-up</c>).</summary>
    ScrollUp,

    /// <summary>The wheel turned down (<c>scroll-down</c>).</summary>
    ScrollDown,
}
