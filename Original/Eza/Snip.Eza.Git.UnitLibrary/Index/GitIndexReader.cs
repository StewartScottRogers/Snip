using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Snip.Eza.Git.Files;

namespace Snip.Eza.Git.Index;

/// <summary>
/// Reads a git index file (versions 2, 3 and 4) into its entries. As in eza 0.23.5, an index is refused when its checksum is
/// wrong (all zeros mean none was written), when it holds an extension that must be understood, such as a split index's, and
/// when a path leads out of the working tree or into a .git folder.
/// </summary>
public static class GitIndexReader
{
    private const int EntryHeaderLength = 62;
    private const int ExtendedFlagsLength = 2;
    private const int ObjectIdLength = 20;

    // Version 4 stores what a path adds to the one before, so a small index can stand for very long ones.
    private const int MaximumPathLength = 4096;
    private const int MaximumPathDepth = 255;
    private const long MaximumTotalPathLength = 1L << 28;
    private static readonly HashSet<string> ForbiddenNames = new(["", ".", "..", ".git"], StringComparer.OrdinalIgnoreCase);
    private const int ExtensionHeaderLength = 8;
    private const ushort AssumeUnchangedFlag = 0x8000;
    private const ushort ExtendedFlag = 0x4000;
    private const ushort SkipWorkTreeFlag = 0x4000;

    /// <summary>
    /// Reads the <c>index</c> file inside <paramref name="gitDirectory"/>; a missing index
    /// reads as an empty one.
    /// </summary>
    /// <param name="gitDirectory">The repository's git directory, usually its <c>.git</c> folder.</param>
    /// <returns>The index's entries, in the order the index holds them.</returns>
    /// <exception cref="InvalidDataException">The index is not a git index of version 2, 3 or 4, is cut short, or is refused for another reason above.</exception>
    public static IReadOnlyList<GitIndexEntry> ReadFromGitDirectory(string gitDirectory)
    {
        ArgumentNullException.ThrowIfNull(gitDirectory);
        return GitFileReader.Read(Path.Combine(gitDirectory, "index")) is byte[] index ? Read(index) : [];
    }

    /// <summary>Reads the entries of a git index from its bytes.</summary>
    /// <param name="index">The whole index file.</param>
    /// <returns>The index's entries, in the order the index holds them.</returns>
    /// <exception cref="InvalidDataException">The bytes are not a git index of version 2, 3 or 4, are cut short, or are refused for another reason above.</exception>
    public static IReadOnlyList<GitIndexEntry> Read(ReadOnlySpan<byte> index) => Read(index, MaximumTotalPathLength);

    /// <summary>Reads the entries of a git index whose paths together are no longer than a bound.</summary>
    /// <param name="index">The whole index file.</param>
    /// <param name="maximumTotalPathLength">The most bytes the paths may be, in all.</param>
    /// <returns>The index's entries, in the order the index holds them.</returns>
    /// <exception cref="InvalidDataException">As for the public one, or the paths are longer.</exception>
    internal static IReadOnlyList<GitIndexEntry> Read(ReadOnlySpan<byte> index, long maximumTotalPathLength)
    {
        uint version = ReadVersion(index);
        uint count = BinaryPrimitives.ReadUInt32BigEndian(index[8..]);
        List<GitIndexEntry> entries = [];
        int offset = 12;
        byte[] previousPath = [];
        long totalPathLength = 0;
        for (uint entryNumber = 0; entryNumber < count; entryNumber++)
        {
            entries.Add(ReadEntry(index, ref offset, version == 4, ref previousPath));
            totalPathLength += previousPath.Length;
            if (totalPathLength > maximumTotalPathLength)
            {
                throw new InvalidDataException("The git index holds more paths than a repository has.");
            }
        }

        CheckWhatFollows(index, offset);
        return entries;
    }

    private static void CheckWhatFollows(ReadOnlySpan<byte> index, int offset)
    {
        int checksumStart = index.Length - ObjectIdLength;
        while (offset < checksumStart)
        {
            offset = EndOfExtension(index, offset, checksumStart);
        }

        if (offset > checksumStart || !HasItsChecksum(index[..checksumStart], index[checksumStart..]))
        {
            throw new InvalidDataException("The git index does not match its checksum.");
        }
    }

    // One whose name starts with a capital may be passed over.
    private static int EndOfExtension(ReadOnlySpan<byte> index, int offset, int checksumStart)
    {
        ReadOnlySpan<byte> header = Slice(index, offset, ExtensionHeaderLength);
        long end = offset + ExtensionHeaderLength + (long)BinaryPrimitives.ReadUInt32BigEndian(header[4..]);
        return char.IsAsciiLetterUpper((char)header[0]) && end <= checksumStart
            ? (int)end
            : throw new InvalidDataException("The git index holds an extension that is not understood or is cut short.");
    }

    private static bool HasItsChecksum(ReadOnlySpan<byte> content, ReadOnlySpan<byte> checksum) =>
        !checksum.ContainsAnyExcept((byte)0) || checksum.SequenceEqual(SHA1.HashData(content));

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
        bool skipsWorkTree = (flags & ExtendedFlag) != 0 && (BinaryPrimitives.ReadUInt16BigEndian(index[(pathStart - ExtendedFlagsLength)..]) & SkipWorkTreeFlag) != 0;
        return new GitIndexEntry(
            CheckedPath(Encoding.UTF8.GetString(path)),
            (flags >> 12) & 0x3,
            BinaryPrimitives.ReadUInt32BigEndian(header[24..]),
            Convert.ToHexStringLower(header.Slice(40, ObjectIdLength)),
            BinaryPrimitives.ReadUInt32BigEndian(header[36..]),
            BinaryPrimitives.ReadUInt32BigEndian(header[8..]),
            BinaryPrimitives.ReadUInt32BigEndian(header[12..]))
        {
            IsTakenAsUnchanged = (flags & AssumeUnchangedFlag) != 0 || skipsWorkTree,
        };
    }

    private static string CheckedPath(string path)
    {
        int depth = 0;
        foreach (Range range in path.AsSpan().Split('/'))
        {
            depth += ForbiddenNames.GetAlternateLookup<ReadOnlySpan<char>>().Contains(path.AsSpan(range)) ? MaximumPathDepth + 1 : 1;
        }

        return depth <= MaximumPathDepth && path.Length <= MaximumPathLength
            ? path
            : throw new InvalidDataException("The git index holds a path no working tree has.");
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
