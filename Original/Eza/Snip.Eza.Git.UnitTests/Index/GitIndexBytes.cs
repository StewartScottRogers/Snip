using System.Buffers.Binary;
using System.Text;

namespace Snip.Eza.Git.Index;

/// <summary>Writes git index bytes by hand for the tests: a header, then entries, in the layout of each version.</summary>
internal static class GitIndexBytes
{
    /// <summary>The object id every hand-written entry carries.</summary>
    public const string BlobId = "e69de29bb2d1d6434b8b29ae775ad8c2e48c5391";

    /// <summary>The checksum git writes when told to leave it out.</summary>
    public static readonly byte[] NoChecksum = new byte[20];

    /// <summary>The DIRC signature, the version and the entry count.</summary>
    public static byte[] Header(uint version, uint count)
    {
        byte[] header = new byte[12];
        "DIRC"u8.CopyTo(header);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4), version);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(8), count);
        return header;
    }

    /// <summary>The 62 fixed bytes of an entry: times, mode 100644, size, id and flags.</summary>
    public static byte[] EntryHeader(int stage, int pathLength, bool extended)
    {
        byte[] header = new byte[62];
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(8), 1_700_000_000);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(12), 5);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(24), 0x81A4);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(36), 7);
        Convert.FromHexString(BlobId).CopyTo(header, 40);
        int flags = (stage << 12) | Math.Min(pathLength, 0xFFF) | (extended ? 0x4000 : 0);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(60), (ushort)flags);
        return header;
    }

    /// <summary>A version 2 or 3 entry: the path NUL padded so the entry fills a multiple of 8 bytes.</summary>
    public static byte[] PaddedEntry(string path, int stage = 0, bool extended = false)
    {
        byte[] pathBytes = Encoding.UTF8.GetBytes(path);
        byte[] fixedPart = [.. EntryHeader(stage, pathBytes.Length, extended), .. extended ? new byte[2] : [], .. pathBytes];
        int paddedLength = (fixedPart.Length + 8) & ~7;
        return [.. fixedPart, .. new byte[paddedLength - fixedPart.Length]];
    }

    /// <summary>A version 4 entry: the strip count as given, then the NUL-terminated suffix.</summary>
    public static byte[] CompressedEntry(byte[] stripVarint, string suffix, bool extended = false) =>
        [.. EntryHeader(0, suffix.Length, extended), .. extended ? new byte[2] : [], .. stripVarint, .. Encoding.UTF8.GetBytes(suffix), 0];

    /// <summary>The entry the hand-written bytes read back to.</summary>
    public static GitIndexEntry Expected(string path, int stage = 0) =>
        new(path, stage, 0x81A4, BlobId, 7, 1_700_000_000, 5);
}
