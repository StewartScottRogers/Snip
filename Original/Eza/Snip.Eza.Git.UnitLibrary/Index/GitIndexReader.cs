using System.Buffers.Binary;
using System.Text;

namespace Snip.Eza.Git.Index;

/// <summary>
/// Reads a git index file (versions 2, 3 and 4) into its entries, skipping the extensions
/// after them and leaving the trailing checksum unchecked.
/// </summary>
public static class GitIndexReader
{
    private const int EntryHeaderLength = 62;
    private const int ExtendedFlagsLength = 2;
    private const int ObjectIdLength = 20;
    private const ushort ExtendedFlag = 0x4000;

    /// <summary>
    /// Reads the <c>index</c> file inside <paramref name="gitDirectory"/>; a missing index
    /// reads as an empty one.
    /// </summary>
    /// <param name="gitDirectory">The repository's git directory, usually its <c>.git</c> folder.</param>
    /// <returns>The index's entries, in the order the index holds them.</returns>
    /// <exception cref="InvalidDataException">The index is not a git index of version 2, 3 or 4, or is cut short.</exception>
    public static IReadOnlyList<GitIndexEntry> ReadFromGitDirectory(string gitDirectory)
    {
        ArgumentNullException.ThrowIfNull(gitDirectory);
        string indexPath = Path.Combine(gitDirectory, "index");
        return File.Exists(indexPath) ? Read(File.ReadAllBytes(indexPath)) : [];
    }

    /// <summary>Reads the entries of a git index from its bytes.</summary>
    /// <param name="index">The whole index file.</param>
    /// <returns>The index's entries, in the order the index holds them.</returns>
    /// <exception cref="InvalidDataException">The bytes are not a git index of version 2, 3 or 4, or are cut short.</exception>
    public static IReadOnlyList<GitIndexEntry> Read(ReadOnlySpan<byte> index)
    {
        uint version = ReadVersion(index);
        uint count = BinaryPrimitives.ReadUInt32BigEndian(index[8..]);
        List<GitIndexEntry> entries = [];
        int offset = 12;
        byte[] previousPath = [];
        for (uint entryNumber = 0; entryNumber < count; entryNumber++)
        {
            entries.Add(ReadEntry(index, ref offset, version == 4, ref previousPath));
        }

        return entries;
    }

    private static uint ReadVersion(ReadOnlySpan<byte> index)
    {
        if (index.Length < 12 || !index[..4].SequenceEqual("DIRC"u8))
        {
            throw new InvalidDataException("The git index does not start with the DIRC signature.");
        }

        uint version = BinaryPrimitives.ReadUInt32BigEndian(index[4..]);
        return version is >= 2 and <= 4
            ? version
            : throw new InvalidDataException($"The git index version {version} is not 2, 3 or 4.");
    }

    private static GitIndexEntry ReadEntry(ReadOnlySpan<byte> index, ref int offset, bool prefixCompressed, ref byte[] previousPath)
    {
        ReadOnlySpan<byte> header = Slice(index, offset, EntryHeaderLength);
        ushort flags = BinaryPrimitives.ReadUInt16BigEndian(header[60..]);
        int pathStart = offset + EntryHeaderLength + ((flags & ExtendedFlag) != 0 ? ExtendedFlagsLength : 0);
        byte[] path = prefixCompressed
            ? ReadCompressedPath(index, pathStart, previousPath, out offset)
            : ReadPaddedPath(index, offset, pathStart, out offset);
        previousPath = path;
        return new GitIndexEntry(
            Encoding.UTF8.GetString(path),
            (flags >> 12) & 0x3,
            BinaryPrimitives.ReadUInt32BigEndian(header[24..]),
            Convert.ToHexStringLower(header.Slice(40, ObjectIdLength)),
            BinaryPrimitives.ReadUInt32BigEndian(header[36..]),
            BinaryPrimitives.ReadUInt32BigEndian(header[8..]),
            BinaryPrimitives.ReadUInt32BigEndian(header[12..]));
    }

    private static byte[] ReadPaddedPath(ReadOnlySpan<byte> index, int entryStart, int pathStart, out int nextEntry)
    {
        byte[] path = ReadNulTerminated(index, pathStart);
        int entryLength = pathStart - entryStart + path.Length;
        nextEntry = entryStart + ((entryLength + 8) & ~7);
        return path;
    }

    private static byte[] ReadCompressedPath(ReadOnlySpan<byte> index, int pathStart, byte[] previousPath, out int nextEntry)
    {
        int position = pathStart;
        int strip = ReadOffsetVarint(index, ref position);
        if ((uint)strip > (uint)previousPath.Length)
        {
            throw new InvalidDataException("A git index version 4 path strips more than the previous path holds.");
        }

        byte[] suffix = ReadNulTerminated(index, position);
        nextEntry = position + suffix.Length + 1;
        return [.. previousPath.AsSpan(0, previousPath.Length - strip), .. suffix];
    }

    private static int ReadOffsetVarint(ReadOnlySpan<byte> index, ref int position)
    {
        byte current = Slice(index, position++, 1)[0];
        int value = current & 0x7F;
        while ((current & 0x80) != 0)
        {
            current = Slice(index, position++, 1)[0];
            value = ((value + 1) << 7) | (current & 0x7F);
        }

        return value;
    }

    private static byte[] ReadNulTerminated(ReadOnlySpan<byte> index, int start)
    {
        int length = start <= index.Length ? index[start..].IndexOf((byte)0) : -1;
        return length < 0 ? throw Truncated() : index.Slice(start, length).ToArray();
    }

    private static ReadOnlySpan<byte> Slice(ReadOnlySpan<byte> index, int start, int length) =>
        start + length <= index.Length ? index.Slice(start, length) : throw Truncated();

    private static InvalidDataException Truncated() => new("The git index is cut short.");
}
