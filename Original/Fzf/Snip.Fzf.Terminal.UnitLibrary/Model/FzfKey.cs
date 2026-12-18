namespace Snip.Fzf.Terminal.Model;

/// <summary>
/// The key of a <see cref="FzfKeyEvent"/>. With <see cref="FzfKeyModifiers"/> and, for
/// <see cref="Character"/>, the character itself, it names every key fzf 0.76.0 accepts in
/// <c>--bind</c> and <c>--expect</c> (Snip.Fzf.Options' <c>FzfKeyNames</c>): <c>ctrl-a</c> is
/// <see cref="Character"/> <c>a</c> with <see cref="FzfKeyModifiers.Ctrl"/>, <c>alt-up</c> is
/// <see cref="Up"/> with <see cref="FzfKeyModifiers.Alt"/>, <c>btab</c> and <c>shift-tab</c> are
/// <see cref="Tab"/> with <see cref="FzfKeyModifiers.Shift"/>. The non-key events of <c>--bind</c>
/// (<c>change</c>, <c>start</c>, <c>load</c>, <c>resize</c> and the like) are raised by the finder,
/// and the mouse names by <see cref="FzfMouseEvent"/>.
/// </summary>
public enum FzfKey
{
    /// <summary>A character key: a printable character, <c>ctrl-</c> a letter or one of <c>/ ^ 6 _ \ ]</c>, <c>alt-</c> a character, <c>ctrl-alt-</c> a letter.</summary>
    Character,

    /// <summary><c>space</c> (<c>ctrl-space</c>, <c>alt-space</c> with modifiers).</summary>
    Space,

    /// <summary><c>enter</c> or <c>return</c> (<c>alt-enter</c>).</summary>
    Enter,

    /// <summary><c>tab</c>; with Shift, <c>btab</c> or <c>shift-tab</c>.</summary>
    Tab,

    /// <summary><c>backspace</c>, <c>bspace</c> or <c>bs</c> (<c>ctrl-bs</c>, <c>alt-bs</c>, <c>ctrl-alt-bs</c>).</summary>
    Backspace,

    /// <summary><c>esc</c>.</summary>
    Escape,

    /// <summary><c>up</c>.</summary>
    Up,

    /// <summary><c>down</c>.</summary>
    Down,

    /// <summary><c>left</c>.</summary>
    Left,

    /// <summary><c>right</c>.</summary>
    Right,

    /// <summary><c>home</c>.</summary>
    Home,

    /// <summary><c>end</c>.</summary>
    End,

    /// <summary><c>insert</c>.</summary>
    Insert,

    /// <summary><c>delete</c> or <c>del</c>.</summary>
    Delete,

    /// <summary><c>page-up</c> or <c>pgup</c>.</summary>
    PageUp,

    /// <summary><c>page-down</c> or <c>pgdn</c>.</summary>
    PageDown,

    /// <summary><c>f1</c>.</summary>
    F1,

    /// <summary><c>f2</c>.</summary>
    F2,

    /// <summary><c>f3</c>.</summary>
    F3,

    /// <summary><c>f4</c>.</summary>
    F4,

    /// <summary><c>f5</c>.</summary>
    F5,

    /// <summary><c>f6</c>.</summary>
    F6,

    /// <summary><c>f7</c>.</summary>
    F7,

    /// <summary><c>f8</c>.</summary>
    F8,

    /// <summary><c>f9</c>.</summary>
    F9,

    /// <summary><c>f10</c>.</summary>
    F10,

    /// <summary><c>f11</c>.</summary>
    F11,

    /// <summary><c>f12</c>.</summary>
    F12,
}
