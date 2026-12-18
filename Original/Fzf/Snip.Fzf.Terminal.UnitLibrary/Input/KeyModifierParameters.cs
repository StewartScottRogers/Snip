using System.Collections.Frozen;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Input;

/// <summary>
/// The modifier parameter of a key sequence (<c>ESC[1;5A</c>, <c>ESC[3;2~</c>) as fzf 0.76.0 reads it: one
/// digit is xterm's 1 plus Shift 1, Alt 2 and Ctrl 4, with 9 for Alt (iTerm2); two digits from 10 to 16 are
/// Alt with Ctrl for 13 to 16 and Shift for 10, 12, 14 and 16 (Kitty's Cmd and iTerm2's Alt).
/// </summary>
internal static class KeyModifierParameters
{
    private const FzfKeyModifiers Shift = FzfKeyModifiers.Shift;
    private const FzfKeyModifiers Alt = FzfKeyModifiers.Alt;
    private const FzfKeyModifiers Ctrl = FzfKeyModifiers.Ctrl;

    private static readonly FrozenDictionary<byte, FzfKeyModifiers> OneDigit = new Dictionary<byte, FzfKeyModifiers>
    {
        [(byte)'2'] = Shift,
        [(byte)'3'] = Alt,
        [(byte)'4'] = Alt | Shift,
        [(byte)'5'] = Ctrl,
        [(byte)'6'] = Ctrl | Shift,
        [(byte)'7'] = Ctrl | Alt,
        [(byte)'8'] = Ctrl | Alt | Shift,
        [(byte)'9'] = Alt,
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<byte, FzfKeyModifiers> SecondOfTwoDigits = new Dictionary<byte, FzfKeyModifiers>
    {
        [(byte)'0'] = Alt | Shift,
        [(byte)'1'] = Alt,
        [(byte)'2'] = Alt | Shift,
        [(byte)'3'] = Ctrl | Alt,
        [(byte)'4'] = Ctrl | Alt | Shift,
        [(byte)'5'] = Ctrl | Alt,
        [(byte)'6'] = Ctrl | Alt | Shift,
    }.ToFrozenDictionary();

    /// <summary>The modifiers of a one-digit parameter from 2 to 9.</summary>
    public static bool TryOneDigit(byte digit, out FzfKeyModifiers modifiers) => OneDigit.TryGetValue(digit, out modifiers);

    /// <summary>The modifiers of a two-digit parameter 1<paramref name="digit"/>, from 10 to 16.</summary>
    public static bool TryTwoDigits(byte digit, out FzfKeyModifiers modifiers) => SecondOfTwoDigits.TryGetValue(digit, out modifiers);

    /// <summary>The modifiers of a one-digit parameter of an arrow, Home or End key, where 1 means none.</summary>
    public static FzfKeyModifiers OfArrowDigit(byte digit) => OneDigit.GetValueOrDefault(digit, FzfKeyModifiers.None);
}
