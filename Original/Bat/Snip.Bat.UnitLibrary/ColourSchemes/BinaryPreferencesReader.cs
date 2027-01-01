using System.Buffers.Binary;
using System.Text;

namespace Snip.Bat.ColourSchemes;

/// <summary>Finds <c>AppleInterfaceStyle</c> in a binary property list (<c>bplist00</c>). Every object reachable from the top
/// one is checked, without recursion. A cycle, a reference or length past the objects, an unknown kind of object or more
/// references than the file has bytes makes it unreadable, so no content takes more than time and memory in proportion to its length.</summary>
internal sealed class BinaryPreferencesReader
{
    private const int HeaderLength = 8;
    private const int TrailerLength = 32;
    private const byte Open = 1;
    private const byte Checked = 2;

    // The kinds whose marker holds an element count: data, the two strings, array and dictionary.
    private const int CountedKinds = (1 << 0x4) | (1 << 0x5) | (1 << 0x6) | (1 << 0xA) | (1 << 0xD);

    // The bytes after the marker of null, false, true, an integer, a real and a date.
    private static readonly Dictionary<int, int> ScalarLengths = new()
    {
        [0x00] = 0,
        [0x08] = 0,
        [0x09] = 0,
        [0x10] = 1,
        [0x11] = 2,
        [0x12] = 4,
        [0x13] = 8,
        [0x14] = 16,
        [0x22] = 4,
        [0x23] = 8,
        [0x33] = 8,
    };

    private readonly byte[] file;
    private readonly int offsetSize;
    private readonly int referenceSize;
    private readonly int objectCount;
    private readonly int tableOffset;
    private readonly byte[] states;
    private int referencesLeft;

    private BinaryPreferencesReader(byte[] file, int offsetSize, int referenceSize, int objectCount, int tableOffset)
    {
        this.file = file;
        this.offsetSize = offsetSize;
        this.referenceSize = referenceSize;
        this.objectCount = objectCount;
        this.tableOffset = tableOffset;
        states = new byte[objectCount];
        referencesLeft = file.Length;
    }

    /// <summary>Reads the property list.</summary>
    /// <param name="file">The content, which starts with <c>bplist00</c>.</param>
    /// <returns>The appearance it gives, or <see langword="null"/> when it is malformed or its top object is no dictionary.</returns>
    public static AppearanceStyle? Read(byte[] file)
    {
        if (file.Length < HeaderLength + TrailerLength)
        {
            return null;
        }

        ReadOnlySpan<byte> trailer = file.AsSpan(file.Length - TrailerLength);
        int offsetSize = trailer[6];
        int referenceSize = trailer[7];
        ulong objects = BinaryPrimitives.ReadUInt64BigEndian(trailer[8..]);
        ulong top = BinaryPrimitives.ReadUInt64BigEndian(trailer[16..]);
        ulong table = BinaryPrimitives.ReadUInt64BigEndian(trailer[24..]);
        if (!IsIntegerSize(offsetSize) || !IsIntegerSize(referenceSize) || !IsTable(file.Length, table, objects, offsetSize) || top >= objects)
        {
            return null;
        }

        BinaryPreferencesReader reader = new(file, offsetSize, referenceSize, (int)objects, (int)table);
        return reader.ReadTopDictionary((int)top);
    }

    private static bool IsIntegerSize(int size) => size is >= 1 and <= 8;

    // The offset table lies between the header and the trailer and holds every object's offset.
    private static bool IsTable(int length, ulong table, ulong objects, int offsetSize) =>
        table >= HeaderLength && table <= (ulong)(length - TrailerLength) && objects <= ((ulong)(length - TrailerLength) - table) / (ulong)offsetSize;

    private static ulong Unsigned(ReadOnlySpan<byte> bigEndian)
    {
        ulong value = 0;
        foreach (byte next in bigEndian)
        {
            value = (value << 8) | next;
        }

        return value;
    }

    private AppearanceStyle? ReadTopDictionary(int top)
    {
        if (ReadObject(top) is not BinaryObject root || root.Kind != 0xD || !CheckReachable(top, root))
        {
            return null;
        }

        string? style = null;
        for (int entry = 0; entry < root.Count; entry++)
        {
            if (Text(Reference(root, entry), AppearanceStyle.Key.Length) == AppearanceStyle.Key)
            {
                style = Text(Reference(root, root.Count + entry), "Dark".Length);
            }
        }

        return new AppearanceStyle(style);
    }

    // Depth first over the references; an object met again while still open holds itself.
    private bool CheckReachable(int top, BinaryObject root)
    {
        Stack<(int Index, BinaryObject Value, int Next)> open = new();
        states[top] = Open;
        open.Push((top, root, 0));
        while (open.TryPop(out (int Index, BinaryObject Value, int Next) frame))
        {
            if (frame.Next == frame.Value.References)
            {
                states[frame.Index] = Checked;
                continue;
            }

            open.Push((frame.Index, frame.Value, frame.Next + 1));
            if (!Follow(frame.Value, frame.Next, open))
            {
                return false;
            }
        }

        return true;
    }

    private bool Follow(BinaryObject parent, int reference, Stack<(int Index, BinaryObject Value, int Next)> open)
    {
        int child = Reference(parent, reference);
        if (!CanFollow(child, parent, reference) || ReadObject(child) is not BinaryObject value)
        {
            return false;
        }

        if (states[child] != Checked)
        {
            states[child] = Open;
            open.Push((child, value, 0));
        }

        return true;
    }

    // A dictionary's keys, its first references, are strings.
    private bool CanFollow(int child, BinaryObject parent, int reference) =>
        referencesLeft-- > 0 && child >= 0 && states[child] != Open && (!parent.IsKey(reference) || IsString(ReadObject(child)));

    private static bool IsString(BinaryObject? value) => value is { Kind: 0x5 or 0x6 };
    // The object a container's reference names, or -1 when there is no such object.
    private int Reference(BinaryObject container, int reference)
    {
        ulong index = Unsigned(file.AsSpan(container.Start + (reference * referenceSize), referenceSize));
        return index < (ulong)objectCount ? (int)index : -1;
    }

    // Only called with references CheckReachable has checked.
    private string? Text(int index, int longest)
    {
        BinaryObject value = ReadObject(index)!.Value;
        if (value.Kind is not (0x5 or 0x6) || value.Count > longest)
        {
            return null;
        }

        Encoding encoding = value.Kind == 0x5 ? Encoding.ASCII : Encoding.BigEndianUnicode;
        return encoding.GetString(file, value.Start, value.Kind == 0x5 ? value.Count : value.Count * 2);
    }

    // An object's kind, element count and where its content starts; null when it does not lie whole among the objects.
    private BinaryObject? ReadObject(int index)
    {
        ulong offset = Unsigned(file.AsSpan(tableOffset + (index * offsetSize), offsetSize));
        if (offset < HeaderLength || offset >= (ulong)tableOffset)
        {
            return null;
        }

        int start = (int)offset;
        int marker = file[start];
        return (CountedKinds & (1 << (marker >> 4))) != 0
            ? Counted(marker >> 4, marker & 0x0F, start + 1)
            : Scalar(marker, start + 1);
    }

    // A UID holds one byte more than its marker says.
    private BinaryObject? Scalar(int marker, int start)
    {
        int length = marker >> 4 == 0x8 ? (marker & 0x0F) + 1 : ScalarLengths.GetValueOrDefault(marker, -1);
        return length >= 0 && length <= tableOffset - start ? new BinaryObject(marker >> 4, 0, start) : null;
    }

    private BinaryObject? Counted(int kind, int low, int start)
    {
        ulong count = (ulong)low;
        if (low == 0x0F && !TryReadCount(ref start, out count))
        {
            return null;
        }

        return count <= (ulong)((tableOffset - start) / ElementLength(kind)) ? new BinaryObject(kind, (int)count, start) : null;
    }

    // A count of 15 or more follows the marker as an integer object.
    private bool TryReadCount(ref int start, out ulong count)
    {
        count = 0;
        if (start >= tableOffset || file[start] is < 0x10 or > 0x13)
        {
            return false;
        }

        int size = 1 << (file[start] & 0x0F);
        if (size >= tableOffset - start)
        {
            return false;
        }

        count = Unsigned(file.AsSpan(start + 1, size));
        start += 1 + size;
        return true;
    }

    private int ElementLength(int kind) => kind switch
    {
        0x6 => 2,
        0xA => referenceSize,
        0xD => 2 * referenceSize,
        _ => 1,
    };
    private readonly record struct BinaryObject(int Kind, int Count, int Start)
    {
        public int References => Kind switch
        {
            0xA => Count,
            0xD => 2 * Count,
            _ => 0,
        };

        public bool IsKey(int reference) => Kind == 0xD && reference < Count;
    }
}
