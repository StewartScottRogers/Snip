using System.Buffers.Binary;

namespace Snip.Gdu.Scanner.Archives;

/// <summary>
/// The extra fields of a zip entry, as Go's <c>archive/zip</c> reads them: sizes over 4 GiB (zip64) and the exact
/// modification times NTFS, Unix and Info-ZIP writers add. Fields it does not know, or cannot read, are passed over.
/// </summary>
internal sealed class ZipExtraFields
{
    private const int Zip64 = 0x0001;
    private const int Ntfs = 0x000a;
    private const int Unix = 0x000d;
    private const int ExtendedTimestamp = 0x5455;
    private const int InfoZipUnix = 0x5855;

    private readonly bool _offsetIsInZip64;

    private ZipExtraFields(uint size, uint compressedSize, uint headerOffset)
    {
        Size = size;
        CompressedSize = compressedSize;
        _offsetIsInZip64 = headerOffset == uint.MaxValue;
    }

    /// <summary>Gets the entry's size when extracted.</summary>
    public ulong Size { get; private set; }

    /// <summary>Gets what the entry takes in the archive.</summary>
    public ulong CompressedSize { get; private set; }

    /// <summary>Gets the exact modification time, or <see langword="null"/> when no field holds one.</summary>
    public DateTimeOffset? ModificationTime { get; private set; }

    /// <summary>Gets a value indicating whether a zip64 field is too short for the values it must hold, which makes the entry's header invalid.</summary>
    public bool IsMalformed { get; private set; }

    /// <summary>Reads an entry's extra fields.</summary>
    /// <param name="fields">Their bytes.</param>
    /// <param name="size">The entry's 32-bit size when extracted.</param>
    /// <param name="compressedSize">Its 32-bit size in the archive.</param>
    /// <param name="headerOffset">The 32-bit offset of its local header.</param>
    public static ZipExtraFields Read(ReadOnlySpan<byte> fields, uint size, uint compressedSize, uint headerOffset)
    {
        ZipExtraFields extra = new(size, compressedSize, headerOffset);
        while (TryTakeField(ref fields, out int tag, out ReadOnlySpan<byte> field))
        {
            extra.ReadField(tag, field);
        }

        return extra;
    }

    private static bool TryTakeField(ref ReadOnlySpan<byte> fields, out int tag, out ReadOnlySpan<byte> field)
    {
        tag = 0;
        field = default;
        if (fields.Length < 4)
        {
            return false;
        }

        tag = BinaryPrimitives.ReadUInt16LittleEndian(fields);
        int length = BinaryPrimitives.ReadUInt16LittleEndian(fields[2..]);
        fields = fields[4..];
        if (fields.Length < length)
        {
            return false;
        }

        field = fields[..length];
        fields = fields[length..];
        return true;
    }

    private void ReadField(int tag, ReadOnlySpan<byte> field)
    {
        if (tag == Zip64)
        {
            ReadZip64(field);
        }
        else if (tag == Ntfs)
        {
            ReadNtfsTime(field);
        }
        else if (tag == ExtendedTimestamp)
        {
            ReadExtendedTimestamp(field);
        }
        else if (tag == Unix || tag == InfoZipUnix)
        {
            ReadUnixTime(field, 4);
        }
    }

    private void ReadUnixTime(ReadOnlySpan<byte> field, int offset)
    {
        if (field.Length >= offset + 4)
        {
            ModificationTime = ArchiveTime.FromUnixSeconds(BinaryPrimitives.ReadUInt32LittleEndian(field[offset..]));
        }
    }

    // Flags first: bit 0 says that the modification time follows.
    private void ReadExtendedTimestamp(ReadOnlySpan<byte> field)
    {
        if (!field.IsEmpty && (field[0] & 1) != 0)
        {
            ReadUnixTime(field, 1);
        }
    }

    // Holds, in this order, only the values whose 32-bit field is full.
    private void ReadZip64(ReadOnlySpan<byte> field)
    {
        if (Size == uint.MaxValue)
        {
            Size = TakeUInt64(ref field);
        }

        if (CompressedSize == uint.MaxValue)
        {
            CompressedSize = TakeUInt64(ref field);
        }

        if (_offsetIsInZip64)
        {
            TakeUInt64(ref field);
        }
    }

    private ulong TakeUInt64(ref ReadOnlySpan<byte> field)
    {
        if (field.Length < 8)
        {
            IsMalformed = true;
            return 0;
        }

        ulong value = BinaryPrimitives.ReadUInt64LittleEndian(field);
        field = field[8..];
        return value;
    }

    // Four reserved bytes, then attributes laid out as the extra fields are; attribute 1 holds the three file times.
    private void ReadNtfsTime(ReadOnlySpan<byte> field)
    {
        ReadOnlySpan<byte> attributes = field.Length < 4 ? default : field[4..];
        while (TryTakeField(ref attributes, out int tag, out ReadOnlySpan<byte> attribute))
        {
            if (tag == 1 && attribute.Length == 24)
            {
                ModificationTime = ArchiveTime.FromWindowsTicks(BinaryPrimitives.ReadInt64LittleEndian(attribute));
            }
        }
    }
}
