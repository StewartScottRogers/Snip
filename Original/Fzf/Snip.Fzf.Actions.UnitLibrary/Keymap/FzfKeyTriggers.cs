using System.Collections.Frozen;
using System.Text;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// The <c>--bind</c> trigger a decoded key press sets off, spelled as Snip.Fzf.Options' <c>FzfBindingTrigger</c>
/// spells it, so a key press and a binding of that key compare equal.
/// </summary>
public static class FzfKeyTriggers
{
    private static readonly FrozenDictionary<FzfKey, string> NamedKeys = new Dictionary<FzfKey, string>
    {
        [FzfKey.Escape] = "esc",
        [FzfKey.Up] = "up",
        [FzfKey.Down] = "down",
        [FzfKey.Left] = "left",
        [FzfKey.Right] = "right",
        [FzfKey.Home] = "home",
        [FzfKey.End] = "end",
        [FzfKey.Insert] = "insert",
        [FzfKey.Delete] = "delete",
        [FzfKey.PageUp] = "page-up",
        [FzfKey.PageDown] = "page-down",
        [FzfKey.F1] = "f1",
        [FzfKey.F2] = "f2",
        [FzfKey.F3] = "f3",
        [FzfKey.F4] = "f4",
        [FzfKey.F5] = "f5",
        [FzfKey.F6] = "f6",
        [FzfKey.F7] = "f7",
        [FzfKey.F8] = "f8",
        [FzfKey.F9] = "f9",
        [FzfKey.F10] = "f10",
        [FzfKey.F11] = "f11",
        [FzfKey.F12] = "f12",
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<string, string> ControlSpellings = new Dictionary<string, string>
    {
        ["ctrl-i"] = "tab",
        ["ctrl-m"] = "enter",
        ["ctrl-6"] = "ctrl-^",
        ["ctrl-_"] = "ctrl-/",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// The trigger of <paramref name="key"/>: <c>ctrl-a</c>, <c>alt-x</c>, <c>shift-tab</c>, <c>ctrl-alt-shift-up</c>,
    /// a character as typed (<c>A</c>), <c>space</c>. <c>ctrl-i</c> is <c>tab</c>, <c>ctrl-m</c> is <c>enter</c>,
    /// <c>alt-enter</c> is <c>ctrl-alt-m</c>, and off Windows <c>ctrl-h</c> and <c>ctrl-alt-h</c> are
    /// <c>ctrl-backspace</c> and <c>ctrl-alt-backspace</c>, as fzf 0.76.0 reads them.
    /// </summary>
    /// <param name="key">The decoded key press.</param>
    /// <param name="isWindows">Whether the finder runs on Windows.</param>
    /// <returns>The trigger.</returns>
    public static FzfBindingTrigger For(FzfKeyEvent key, bool isWindows)
    {
        ArgumentNullException.ThrowIfNull(key);
        return FzfBindingTrigger.Key(Spelling(key, isWindows));
    }

    /// <summary>The character a key types when no binding takes it: a character key without a modifier, or the space bar.</summary>
    /// <param name="trigger">The key's trigger.</param>
    /// <returns>The character, or <see langword="null"/> for a key that types nothing.</returns>
    public static string? TypedCharacter(FzfBindingTrigger trigger)
    {
        if (trigger.Kind != FzfBindingTriggerKind.Key)
        {
            return null;
        }

        return trigger.Name == "space" ? " " : SingleRune(trigger.Name);
    }

    private static string? SingleRune(string name) => name.EnumerateRunes().Count() == 1 ? name : null;

    private static string Spelling(FzfKeyEvent key, bool isWindows) => key.Key switch
    {
        FzfKey.Character => CharacterSpelling(key.Character!.Value.ToString(), key.Modifiers, isWindows),
        FzfKey.Space => Prefix(key.Modifiers & ~FzfKeyModifiers.Shift) + "space",
        FzfKey.Enter => key.Modifiers.HasFlag(FzfKeyModifiers.Alt) ? "ctrl-alt-m" : "enter",
        FzfKey.Tab => key.Modifiers.HasFlag(FzfKeyModifiers.Shift) ? "shift-tab" : "tab",
        FzfKey.Backspace => Prefix(key.Modifiers & ~FzfKeyModifiers.Shift) + "backspace",
        _ => Prefix(key.Modifiers) + NamedKeys[key.Key],
    };

    private static string CharacterSpelling(string character, FzfKeyModifiers modifiers, bool isWindows)
    {
        bool ctrl = modifiers.HasFlag(FzfKeyModifiers.Ctrl);
        bool alt = modifiers.HasFlag(FzfKeyModifiers.Alt);
        if (ctrl)
        {
            return ControlSpelling(alt ? "ctrl-alt-" : "ctrl-", character.ToLowerInvariant(), isWindows);
        }

        string spelled = character == " " ? "space" : character;
        return alt ? "alt-" + spelled : spelled;
    }

    private static string ControlSpelling(string prefix, string character, bool isWindows)
    {
        if (!isWindows && character == "h")
        {
            return prefix + "backspace";
        }

        string spelled = prefix + character;
        return ControlSpellings.GetValueOrDefault(spelled, spelled);
    }

    private static string Prefix(FzfKeyModifiers modifiers)
    {
        StringBuilder prefix = new();
        prefix.Append(modifiers.HasFlag(FzfKeyModifiers.Ctrl) ? "ctrl-" : string.Empty);
        prefix.Append(modifiers.HasFlag(FzfKeyModifiers.Alt) ? "alt-" : string.Empty);
        prefix.Append(modifiers.HasFlag(FzfKeyModifiers.Shift) ? "shift-" : string.Empty);
        return prefix.ToString();
    }
}
