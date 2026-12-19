using System.Collections.Frozen;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Input;

/// <summary>
/// The keys of a CSI (<c>ESC[</c>) or SS3 (<c>ESC O</c>) sequence, translated from the <c>'[', 'O'</c> case of
/// fzf 0.76.0's <c>parseEscSequence</c> (<c>src/tui/light.go</c>, MIT). Both introducers read alike. A result
/// of null means nothing matched and the caller decides, as fzf's code falls out of its switch.
/// </summary>
internal static class CsiKeyParser
{
    private static readonly FrozenDictionary<byte, FzfKey> ThirdByteKeys = new Dictionary<byte, FzfKey>
    {
        [(byte)'A'] = FzfKey.Up,
        [(byte)'B'] = FzfKey.Down,
        [(byte)'C'] = FzfKey.Right,
        [(byte)'D'] = FzfKey.Left,
        [(byte)'H'] = FzfKey.Home,
        [(byte)'F'] = FzfKey.End,
        [(byte)'P'] = FzfKey.F1,
        [(byte)'Q'] = FzfKey.F2,
        [(byte)'R'] = FzfKey.F3,
        [(byte)'S'] = FzfKey.F4,
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<byte, FzfKey> TildeFamilies = new Dictionary<byte, FzfKey>
    {
        [(byte)'3'] = FzfKey.Delete,
        [(byte)'5'] = FzfKey.PageUp,
        [(byte)'6'] = FzfKey.PageDown,
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<byte, FzfKey> RxvtKeys = new Dictionary<byte, FzfKey>
    {
        [(byte)'4'] = FzfKey.End,
        [(byte)'7'] = FzfKey.Home,
        [(byte)'8'] = FzfKey.End,
    }.ToFrozenDictionary();

    /// <summary>F9 to F12, <c>ESC[20~</c> to <c>ESC[24~</c>, by their second digit.</summary>
    private static readonly FrozenDictionary<byte, FzfKey> TwentiesFunctionKeys = new Dictionary<byte, FzfKey>
    {
        [(byte)'0'] = FzfKey.F9,
        [(byte)'1'] = FzfKey.F10,
        [(byte)'3'] = FzfKey.F11,
        [(byte)'4'] = FzfKey.F12,
    }.ToFrozenDictionary();

    /// <summary>F1 to F8, <c>ESC[11~</c> to <c>ESC[19~</c>, by their second digit.</summary>
    private static readonly FrozenDictionary<byte, FzfKey> TeensFunctionKeys = new Dictionary<byte, FzfKey>
    {
        [(byte)'1'] = FzfKey.F1,
        [(byte)'2'] = FzfKey.F2,
        [(byte)'3'] = FzfKey.F3,
        [(byte)'4'] = FzfKey.F4,
        [(byte)'5'] = FzfKey.F5,
        [(byte)'7'] = FzfKey.F6,
        [(byte)'8'] = FzfKey.F7,
        [(byte)'9'] = FzfKey.F8,
    }.ToFrozenDictionary();

    /// <summary>The final bytes of a key with a modifier parameter, <c>ESC[1;5A</c>.</summary>
    private static readonly FrozenDictionary<byte, FzfKey> ModifiedKeys = new Dictionary<byte, FzfKey>
    {
        [(byte)'A'] = FzfKey.Up,
        [(byte)'B'] = FzfKey.Down,
        [(byte)'C'] = FzfKey.Right,
        [(byte)'D'] = FzfKey.Left,
        [(byte)'H'] = FzfKey.Home,
        [(byte)'F'] = FzfKey.End,
    }.ToFrozenDictionary();

    /// <summary>The key of the sequence at the start of <paramref name="sequence"/>, which starts with Escape and an introducer.</summary>
    /// <param name="sequence">The bytes, from the Escape.</param>
    /// <param name="alt">Whether a second Escape came first, which makes a plain arrow an Alt arrow.</param>
    public static ParsedInput? Parse(ReadOnlySpan<byte> sequence, bool alt)
    {
        if (sequence.Length < 3)
        {
            return ParsedInput.Ignored(2);
        }

        byte third = sequence[2];
        if (ThirdByteKeys.TryGetValue(third, out FzfKey key))
        {
            // Only the arrows, A to D, take the Alt of a second Escape.
            return ParsedInput.OfKey(3, key, alt && third <= (byte)'D' ? FzfKeyModifiers.Alt : FzfKeyModifiers.None);
        }

        return third switch
        {
            (byte)'Z' => ParsedInput.OfKey(3, FzfKey.Tab, FzfKeyModifiers.Shift),
            (byte)'<' => MouseReportParser.Parse(sequence),
            >= (byte)'1' and <= (byte)'8' => ParseNumbered(sequence),
            _ => null,
        };
    }

    private static ParsedInput? ParseNumbered(ReadOnlySpan<byte> sequence)
    {
        if (sequence.Length < 4)
        {
            return ParsedInput.Ignored(3);
        }

        return InputFraming.CsiEnd(sequence) < 0 ? null : ParseNumberedKey(sequence);
    }

    private static ParsedInput? ParseNumberedKey(ReadOnlySpan<byte> sequence)
    {
        byte third = sequence[2];
        if (TildeFamilies.TryGetValue(third, out FzfKey family))
        {
            return ParseTildeFamily(sequence, family);
        }

        if (RxvtKeys.TryGetValue(third, out FzfKey rxvtKey))
        {
            return InputFraming.RxvtKeyEnd(sequence[3]) ? ParsedInput.OfKey(4, rxvtKey) : null;
        }

        return third == (byte)'2' ? ParseTwenties(sequence) : ParseOnes(sequence);
    }

    /// <summary><c>ESC[2~</c> (Insert), F9 to F12, and the brackets of a paste.</summary>
    private static ParsedInput ParseTwenties(ReadOnlySpan<byte> sequence)
    {
        if (sequence[3] == (byte)'~')
        {
            return ParsedInput.OfKey(4, FzfKey.Insert);
        }

        int length = 4;
        if (sequence.Length > 4 && sequence[4] == (byte)'~')
        {
            length = 5;
            if (TwentiesFunctionKeys.TryGetValue(sequence[3], out FzfKey functionKey))
            {
                return ParsedInput.OfKey(5, functionKey);
            }
        }

        return IsPasteBracket(sequence) ? ParsedInput.OfPasteBracket(sequence[4] == (byte)'0') : ParsedInput.Ignored(length);
    }

    private static bool IsPasteBracket(ReadOnlySpan<byte> sequence) =>
        sequence.Length > 5 && sequence[3] == (byte)'0' && (sequence[4] is (byte)'0' or (byte)'1') && sequence[5] == (byte)'~';

    /// <summary>Delete, Page Up or Page Down: <c>ESC[3~</c>, with a modifier <c>ESC[3;5~</c> or <c>ESC[3;13~</c>.</summary>
    private static ParsedInput ParseTildeFamily(ReadOnlySpan<byte> sequence, FzfKey key)
    {
        if (sequence[3] == (byte)'~')
        {
            return ParsedInput.OfKey(4, key);
        }

        return TwoDigitTildeKey(sequence, key)
            ?? OneDigitTildeKey(sequence, key)
            ?? ParsedInput.Ignored(HasTwoDigitTildeShape(sequence) ? 7 : 4);
    }

    /// <summary>Whether the sequence reads <c>ESC[3;1N~</c>: a two-digit modifier from 10.</summary>
    private static bool HasTwoDigitTildeShape(ReadOnlySpan<byte> sequence) =>
        sequence.Length > 6 && sequence[6] == (byte)'~' && sequence[4] == (byte)'1';

    private static ParsedInput? TwoDigitTildeKey(ReadOnlySpan<byte> sequence, FzfKey key) =>
        HasTwoDigitTildeShape(sequence) && KeyModifierParameters.TryTwoDigits(sequence[5], out FzfKeyModifiers modifiers)
            ? ParsedInput.OfKey(7, key, modifiers)
            : null;

    /// <summary><c>ESC[3;N~</c>: the key with a one-digit modifier, dropped when the digit is not one; null for another shape.</summary>
    private static ParsedInput? OneDigitTildeKey(ReadOnlySpan<byte> sequence, FzfKey key)
    {
        if (sequence.Length <= 5 || sequence[5] != (byte)'~')
        {
            return null;
        }

        return KeyModifierParameters.TryOneDigit(sequence[4], out FzfKeyModifiers modifiers) ? ParsedInput.OfKey(6, key, modifiers) : ParsedInput.Ignored(6);
    }

    /// <summary><c>ESC[1~</c> (Home), F1 to F8 (<c>ESC[11~</c>), and keys with a modifier parameter (<c>ESC[1;5A</c>).</summary>
    private static ParsedInput? ParseOnes(ReadOnlySpan<byte> sequence)
    {
        byte fourth = sequence[3];
        if (fourth == (byte)'~')
        {
            return ParsedInput.OfKey(4, FzfKey.Home);
        }

        if (TeensFunctionKeys.TryGetValue(fourth, out FzfKey functionKey))
        {
            return sequence.Length > 4 && sequence[4] == (byte)'~' ? ParsedInput.OfKey(5, functionKey) : ParsedInput.Ignored(4);
        }

        return fourth == (byte)';' ? ParseModified(sequence) : null;
    }

    /// <summary>An arrow, Home or End with a modifier parameter: <c>ESC[1;5A</c>, <c>ESC[1;9A</c> or <c>ESC[1;13A</c>.</summary>
    private static ParsedInput? ParseModified(ReadOnlySpan<byte> sequence)
    {
        if (sequence.Length < 6)
        {
            return ParsedInput.Ignored(4);
        }

        byte parameter = sequence[4];
        return parameter is >= (byte)'1' and <= (byte)'9' ? ParseModifierParameter(sequence, parameter) : null;
    }

    private static ParsedInput? ParseModifierParameter(ReadOnlySpan<byte> sequence, byte parameter)
    {
        return parameter == (byte)'1' && KeyModifierParameters.TryTwoDigits(sequence[5], out FzfKeyModifiers twoDigitModifiers)
            ? TwoDigitModifiedKey(sequence, twoDigitModifiers)
            : ModifiedKey(sequence[5], 6, KeyModifierParameters.OfArrowDigit(parameter));
    }

    private static ParsedInput? TwoDigitModifiedKey(ReadOnlySpan<byte> sequence, FzfKeyModifiers modifiers) =>
        sequence.Length < 7 ? ParsedInput.Ignored(6) : ModifiedKey(sequence[6], 7, modifiers);

    private static ParsedInput? ModifiedKey(byte final, int length, FzfKeyModifiers modifiers) =>
        ModifiedKeys.TryGetValue(final, out FzfKey key) ? ParsedInput.OfKey(length, key, modifiers) : null;
}
