using System.Buffers;
using System.Text;

namespace Snip.Gdu.Tui.Input;

/// <summary>
/// Turns the bytes a terminal sends into keys. A sequence split across reads is joined; one still unfinished when
/// <see cref="Expire"/> is called is dropped, or is the Escape key when it is an escape alone. Keys the UI does not
/// know, Alt with a character included, are dropped.
/// </summary>
internal sealed class KeyDecoder
{
    private const byte Escape = 0x1B;

    // What ends ESC[ or ESC O, and the number of ESC[n~.
    private static readonly Dictionary<char, KeyKind> LetteredKeys = new()
    {
        ['A'] = KeyKind.Up,
        ['B'] = KeyKind.Down,
        ['C'] = KeyKind.Right,
        ['D'] = KeyKind.Left,
        ['H'] = KeyKind.Home,
        ['F'] = KeyKind.End,
        ['Z'] = KeyKind.BackTab,
    };

    private static readonly Dictionary<string, KeyKind> NumberedKeys = new(StringComparer.Ordinal)
    {
        ["1"] = KeyKind.Home,
        ["3"] = KeyKind.Delete,
        ["7"] = KeyKind.Home,
        ["4"] = KeyKind.End,
        ["8"] = KeyKind.End,
        ["5"] = KeyKind.PageUp,
        ["6"] = KeyKind.PageDown,
    };

    private static readonly Dictionary<byte, KeyKind> ControlKeys = new()
    {
        [0x01] = KeyKind.LineStart,
        [0x02] = KeyKind.PageUp,
        [0x03] = KeyKind.Interrupt,
        [0x04] = KeyKind.Delete,
        [0x05] = KeyKind.LineEnd,
        [0x06] = KeyKind.PageDown,
        [0x08] = KeyKind.Backspace,
        [0x09] = KeyKind.Tab,
        [0x0B] = KeyKind.DeleteToLineEnd,
        [0x0D] = KeyKind.Enter,
        [0x15] = KeyKind.DeleteLine,
        [0x17] = KeyKind.DeleteWordBefore,
        [0x1A] = KeyKind.Suspend,
        [0x7F] = KeyKind.Backspace,
    };

    private readonly List<byte> pending = [];

    /// <summary>Decodes bytes just read.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The keys now complete.</returns>
    public IReadOnlyList<KeyPress> Decode(ReadOnlySpan<byte> bytes)
    {
        pending.AddRange(bytes);
        return TakeKeys();
    }

    /// <summary>Tells the decoder that nothing followed the bytes it has.</summary>
    /// <returns>The Escape key when that is what they were.</returns>
    public IReadOnlyList<KeyPress> Expire()
    {
        bool isEscape = pending is [Escape];
        pending.Clear();
        return isEscape ? [new KeyPress(KeyKind.Escape)] : [];
    }

    private List<KeyPress> TakeKeys()
    {
        List<KeyPress> keys = [];
        byte[] bytes = [.. pending];
        int start = 0;
        while (start < bytes.Length && Read(bytes.AsSpan(start)) is ( > 0 and int length, var key))
        {
            start += length;
            if (key is KeyPress known)
            {
                keys.Add(known);
            }
        }

        pending.RemoveRange(0, start);
        return keys;
    }

    // The first key and the bytes it takes; no bytes when more must come.
    private static (int Length, KeyPress? Key) Read(ReadOnlySpan<byte> bytes) => bytes[0] switch
    {
        Escape => ReadEscape(bytes),
        < 0x20 or 0x7F => (1, Control(bytes[0])),
        _ => ReadCharacter(bytes),
    };

    private static KeyPress? Control(byte value) => ControlKeys.TryGetValue(value, out KeyKind kind) ? new KeyPress(kind) : null;

    private static (int Length, KeyPress? Key) ReadCharacter(ReadOnlySpan<byte> bytes)
    {
        OperationStatus status = Rune.DecodeFromUtf8(bytes, out Rune rune, out int length);
        if (status == OperationStatus.NeedMoreData)
        {
            return (0, null);
        }

        return (length, status == OperationStatus.Done && rune.IsBmp ? KeyPress.Typed((char)rune.Value) : null);
    }

    private static (int Length, KeyPress? Key) ReadEscape(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 2)
        {
            return (0, null);
        }

        return bytes[1] switch
        {
            (byte)'[' => ReadControlSequence(bytes),
            (byte)'O' => bytes.Length < 3 ? (0, null) : (3, Final((char)bytes[2], string.Empty)),
            Escape => (1, new KeyPress(KeyKind.Escape)),
            _ => ReadAltKey(bytes),
        };
    }

    private static (int Length, KeyPress? Key) ReadAltKey(ReadOnlySpan<byte> bytes)
    {
        (int length, _) = Read(bytes[1..]);
        return (length == 0 ? 0 : length + 1, null);
    }

    private static (int Length, KeyPress? Key) ReadControlSequence(ReadOnlySpan<byte> bytes)
    {
        int final = bytes[2..].IndexOfAnyInRange((byte)0x40, (byte)0x7E);
        return final < 0
            ? (0, null)
            : (final + 3, Final((char)bytes[final + 2], Encoding.ASCII.GetString(bytes.Slice(2, final))));
    }

    // Modifiers, as in ESC[1;5A, are ignored: gdu looks only at the key.
    private static KeyPress? Final(char final, string parameters)
    {
        KeyKind kind;
        bool isKnown = final == '~'
            ? NumberedKeys.TryGetValue(parameters.Split(';')[0], out kind)
            : LetteredKeys.TryGetValue(final, out kind);
        return isKnown ? new KeyPress(kind) : null;
    }
}
