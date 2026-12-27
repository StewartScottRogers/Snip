using System.Buffers;
using System.Text;

namespace Snip.Bat.Pager.Builtin;

/// <summary>Turns the bytes a terminal in raw mode sends, UTF-8 and VT sequences, into keys. A sequence cut in two by a read is kept
/// until the rest arrives.</summary>
internal sealed class PagerKeyReader
{
    private const byte Escape = 0x1B;

    // What follows ESC [ or ESC O.
    private static readonly Dictionary<string, PagerKeyCode> Sequences = new(StringComparer.Ordinal)
    {
        ["A"] = PagerKeyCode.Up,
        ["B"] = PagerKeyCode.Down,
        ["C"] = PagerKeyCode.Right,
        ["D"] = PagerKeyCode.Left,
        ["H"] = PagerKeyCode.Home,
        ["F"] = PagerKeyCode.End,
        ["1;5C"] = PagerKeyCode.ControlRight,
        ["1;5D"] = PagerKeyCode.ControlLeft,
        ["1~"] = PagerKeyCode.Home,
        ["7~"] = PagerKeyCode.Home,
        ["4~"] = PagerKeyCode.End,
        ["8~"] = PagerKeyCode.End,
        ["3~"] = PagerKeyCode.Delete,
        ["5~"] = PagerKeyCode.PageUp,
        ["6~"] = PagerKeyCode.PageDown,
    };

    private readonly List<byte> pending = [];

    /// <summary>Reads the keys in what has arrived.</summary>
    /// <param name="bytes">The bytes of one read; none means no more came in time, so what is kept is read as it is.</param>
    /// <returns>The keys, in order.</returns>
    public IReadOnlyList<PagerKey> Read(ReadOnlySpan<byte> bytes)
    {
        bool isLast = bytes.IsEmpty;
        pending.AddRange(bytes);
        byte[] all = [.. pending];
        List<PagerKey> keys = [];
        int taken = 0;
        while (taken < all.Length)
        {
            (int length, PagerKey key) = ReadOne(all.AsSpan(taken));
            if (length == 0)
            {
                if (!isLast)
                {
                    break;
                }

                (length, key) = (all.Length - taken, new PagerKey(all.Length - taken == 1 && all[taken] == Escape ? PagerKeyCode.Escape : PagerKeyCode.Other));
            }

            keys.Add(key);
            taken += length;
        }

        pending.RemoveRange(0, taken);
        return keys;
    }

    // A length of 0 asks for more bytes.
    private static (int Length, PagerKey Key) ReadOne(ReadOnlySpan<byte> bytes) => bytes[0] switch
    {
        Escape => ReadEscape(bytes),
        (byte)'\r' => (1, new PagerKey(PagerKeyCode.Enter)),
        0x7F => (1, new PagerKey(PagerKeyCode.Backspace)),
        < 0x20 => (1, ControlKey(bytes[0])),
        _ => ReadCharacter(bytes),
    };

    // Bytes 1 to 26 are Ctrl with a letter.
    private static PagerKey ControlKey(byte control) =>
        control is >= 1 and <= 26 ? PagerKey.Ctrl((char)('a' + control - 1)) : new PagerKey(PagerKeyCode.Other);

    private static (int Length, PagerKey Key) ReadCharacter(ReadOnlySpan<byte> bytes)
    {
        OperationStatus status = Rune.DecodeFromUtf8(bytes, out Rune rune, out int length);
        return status switch
        {
            OperationStatus.Done => (length, new PagerKey(PagerKeyCode.Character, rune)),
            OperationStatus.NeedMoreData => (0, default),
            _ => (length, new PagerKey(PagerKeyCode.Other)),
        };
    }

    private static (int Length, PagerKey Key) ReadEscape(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length == 1)
        {
            return (0, default);
        }

        return bytes[1] switch
        {
            (byte)'[' => ReadSequence(bytes),
            (byte)'O' => bytes.Length == 2 ? (0, default) : (3, Named(Encoding.ASCII.GetString(bytes.Slice(2, 1)))),
            Escape => (1, new PagerKey(PagerKeyCode.Escape)),
            _ => (2, new PagerKey(PagerKeyCode.Other)), // Alt with a key.
        };
    }

    // ESC [, parameters, then one byte from @ to ~.
    private static (int Length, PagerKey Key) ReadSequence(ReadOnlySpan<byte> bytes)
    {
        int end = bytes[2..].IndexOfAnyInRange((byte)0x40, (byte)0x7E);
        return end < 0 ? (0, default) : (end + 3, Named(Encoding.ASCII.GetString(bytes.Slice(2, end + 1))));
    }

    // An SGR mouse report is <button;column;row and then M or m.
    private static PagerKey Named(string tail) => new(
        tail.StartsWith("<64;", StringComparison.Ordinal) ? PagerKeyCode.WheelUp
        : tail.StartsWith("<65;", StringComparison.Ordinal) ? PagerKeyCode.WheelDown
        : Sequences.GetValueOrDefault(tail, PagerKeyCode.Other));
}
