using System.Buffers;
using System.Globalization;
using System.Text;

namespace Snip.Gdu.Tui.Input;

/// <summary>
/// Turns the bytes a terminal sends into keys and mouse reports. A sequence split across reads is joined; one still unfinished when
/// <see cref="Expire"/> is called is dropped, or is the Escape key when it is an escape alone. Keys the UI does not
/// know, Alt with a character included, are dropped, and so are a mouse report that says too little and one in the older
/// form <c>ESC[M</c> with three bytes, so that its bytes are not taken for keys. A sequence longer than
/// <see cref="LongestSequence"/> is skipped to its end, so that no input makes the decoder hold more than that.
/// </summary>
internal sealed class KeyDecoder
{
    /// <summary>The most bytes held of a control sequence that has not ended.</summary>
    internal const int LongestSequence = 64;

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

    // Set while the rest of a sequence too long to hold is passed over.
    private bool isSkipping;

    /// <summary>Decodes bytes just read.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The keys now complete.</returns>
    public IReadOnlyList<KeyPress> Decode(ReadOnlySpan<byte> bytes)
    {
        pending.AddRange(isSkipping ? Skip(bytes) : bytes);
        return TakeKeys();
    }

    /// <summary>Tells the decoder that nothing followed the bytes it has.</summary>
    /// <returns>The Escape key when that is what they were.</returns>
    public IReadOnlyList<KeyPress> Expire()
    {
        bool isEscape = pending is [Escape];
        pending.Clear();
        isSkipping = false;
        return isEscape ? [new KeyPress(KeyKind.Escape)] : [];
    }

    // Passes over parameters and, when it is there, the byte that ends the sequence.
    private ReadOnlySpan<byte> Skip(ReadOnlySpan<byte> bytes)
    {
        int end = bytes.IndexOfAnyExceptInRange((byte)0x20, (byte)0x3F);
        if (end < 0)
        {
            return [];
        }

        isSkipping = false;
        return bytes[(bytes[end] == Escape ? end : end + 1)..];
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
        SkipWhatIsTooLong();
        return keys;
    }

    // Only an unfinished control sequence grows this long.
    private void SkipWhatIsTooLong()
    {
        if (pending.Count > LongestSequence)
        {
            pending.Clear();
            isSkipping = true;
        }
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

    // ESC before ESC is the Escape key, so this reads one character or control byte and calls itself no further.
    private static (int Length, KeyPress? Key) ReadAltKey(ReadOnlySpan<byte> bytes)
    {
        (int length, _) = Read(bytes[1..]);
        return (length == 0 ? 0 : length + 1, null);
    }

    // As tcell does: parameters, then a final byte; an escape starts anew, and any other byte ends the sequence unread.
    private static (int Length, KeyPress? Key) ReadControlSequence(ReadOnlySpan<byte> bytes)
    {
        int end = bytes[2..].IndexOfAnyExceptInRange((byte)0x20, (byte)0x3F);
        if (end < 0)
        {
            return (0, null);
        }

        byte final = bytes[end + 2];
        if (final is < 0x40 or > 0x7E)
        {
            return (final == Escape ? end + 2 : end + 3, null);
        }

        return ReadEnded(bytes, end, (char)final);
    }

    // A sequence with its final byte, after the given number of parameter bytes.
    private static (int Length, KeyPress? Key) ReadEnded(ReadOnlySpan<byte> bytes, int end, char final)
    {
        string parameters = Encoding.ASCII.GetString(bytes.Slice(2, end));
        if (final == 'M' && end == 0)
        {
            // The older mouse report: three more bytes.
            return bytes.Length < end + 6 ? (0, null) : (end + 6, null);
        }

        return (end + 3, parameters.StartsWith('<') ? Mouse(final, parameters[1..]) : Final(final, parameters));
    }

    private static KeyPress? Mouse(char final, string parameters)
    {
        if (final is not ('M' or 'm'))
        {
            return null;
        }

        List<int> numbers = NumbersOf(parameters);
        return numbers.Count < 3
            ? null
            : new KeyPress(KeyKind.Mouse, Mouse: new MouseReport(numbers[0], final == 'm', numbers[1] - 1, numbers[2] - 1));
    }

    // As tcell does: a part that is no number is left out, so that those after it move up.
    private static List<int> NumbersOf(string parameters)
    {
        List<int> numbers = [];
        foreach (string part in parameters.Split(';'))
        {
            if (int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
            {
                numbers.Add(number);
            }
        }

        return numbers;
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
