using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// fzf 0.76.0's default keymap, translated from <c>defaultKeymap</c> in <c>src/terminal.go</c> (MIT). The entries
/// for fzf's internal events (<c>Fatal</c>, <c>Invalid</c>, the bracketed paste brackets and the raw mouse event)
/// are left out: no <c>--bind</c> names them, and the finder handles paste and mouse input itself.
/// </summary>
public static class FzfDefaultKeymap
{
    private static readonly (string Key, string[] Actions)[] Table =
    [
        ("ctrl-a", ["beginning-of-line"]),
        ("ctrl-b", ["backward-char"]),
        ("ctrl-c", ["abort"]),
        ("ctrl-g", ["abort"]),
        ("ctrl-q", ["abort"]),
        ("esc", ["abort"]),
        ("ctrl-d", ["delete-char/eof"]),
        ("ctrl-e", ["end-of-line"]),
        ("ctrl-f", ["forward-char"]),
        ("backspace", ["backward-delete-char"]),
        ("ctrl-backspace", ["backward-delete-char"]),
        ("tab", [FzfInternalActionNames.MultiToggleDown]),
        ("shift-tab", [FzfInternalActionNames.MultiToggleUp]),
        ("ctrl-j", ["down"]),
        ("ctrl-k", ["up"]),
        ("ctrl-l", ["clear-screen"]),
        ("enter", ["accept"]),
        ("ctrl-n", ["down-match"]),
        ("ctrl-p", ["up-match"]),
        ("alt-down", ["down-match"]),
        ("alt-up", ["up-match"]),
        ("ctrl-u", ["unix-line-discard"]),
        ("ctrl-w", ["unix-word-rubout"]),
        ("ctrl-y", ["yank"]),
        ("ctrl-/", ["toggle-wrap-word"]),
        ("alt-/", ["toggle-wrap-word"]),
        ("alt-z", ["toggle-zoom"]),
        ("alt-b", ["backward-word"]),
        ("shift-left", ["backward-word"]),
        ("alt-left", ["backward-word"]),
        ("alt-f", ["forward-word"]),
        ("shift-right", ["forward-word"]),
        ("alt-right", ["forward-word"]),
        ("alt-d", ["kill-word"]),
        ("alt-backspace", ["backward-kill-word"]),
        ("up", ["up"]),
        ("down", ["down"]),
        ("left", ["backward-char"]),
        ("right", ["forward-char"]),
        ("home", ["beginning-of-line"]),
        ("end", ["end-of-line"]),
        ("delete", ["delete-char"]),
        ("page-up", ["page-up"]),
        ("page-down", ["page-down"]),
        ("shift-up", ["preview-up"]),
        ("shift-down", ["preview-down"]),
        ("left-click", [FzfInternalActionNames.Click]),
        ("right-click", ["toggle"]),
        ("shift-left-click", ["toggle"]),
        ("shift-right-click", ["toggle"]),
        ("scroll-up", ["up"]),
        ("scroll-down", ["down"]),
        ("shift-scroll-up", ["toggle", "up"]),
        ("shift-scroll-down", ["toggle", "down"]),
        ("preview-scroll-up", ["preview-up"]),
        ("preview-scroll-down", ["preview-down"]),
    ];

    /// <summary>The default bindings, each key with its actions; <c>ctrl-z</c> is bound to <c>sigstop</c> only off Windows.</summary>
    /// <param name="isWindows">Whether the finder runs on Windows.</param>
    /// <returns>A new dictionary, which the caller may change.</returns>
    public static Dictionary<FzfBindingTrigger, IReadOnlyList<FzfBoundAction>> For(bool isWindows)
    {
        Dictionary<FzfBindingTrigger, IReadOnlyList<FzfBoundAction>> keymap = Table.ToDictionary(
            entry => FzfBindingTrigger.Key(entry.Key),
            entry => (IReadOnlyList<FzfBoundAction>)[.. entry.Actions.Select(Plain)]);
        if (!isWindows)
        {
            keymap[FzfBindingTrigger.Key("ctrl-z")] = [Plain(FzfInternalActionNames.SignalStop)];
        }

        return keymap;
    }

    /// <summary>An action without an argument.</summary>
    /// <param name="name">The action's name.</param>
    /// <returns>The bound action.</returns>
    public static FzfBoundAction Plain(string name) => new(name, null, FzfActionArgumentForm.None);
}
