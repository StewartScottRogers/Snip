using System.Text;

namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Reads a Git index (<c>.git/index</c>, versions 2, 3 and 4): the object each staged path's blob has.
/// </summary>
public static class GitIndex
{
    private const uint Signature = 0x44495243;
    private const int StatBytes = 40;
    private const ushort ExtendedFlag = 0x4000;
    private const ushort StageMask = 0x3000;

    /// <summary>
    /// Reads the stage-0 entries of an index.
    /// </summary>
    /// <param name="bytes">The index file.</param>
    /// <returns>Each path (relative to the working tree, <c>/</c>-separated) and its blob's object name in lowercase hex.</returns>
    /// <exception cref="InvalidDataException">The bytes are not a Git index of version 2, 3 or 4.</exception>
    public static IReadOnlyDictionary<string, string> ReadEntries(byte[] bytes)
    {
        GitByteReader reader = new(bytes, 0);
        uint version = ReadHeader(reader);
        uint count = reader.ReadUInt32BigEndian();
        Dictionary<string, string> entries = new(StringComparer.Ordinal);
        byte[] previousPath = [];
        for (uint entry = 0; entry < count; entry++)
        {
            previousPath = ReadEntry(reader, version, previousPath, entries);
        }

        return entries;
    }

    private static uint ReadHeader(GitByteReader reader)
    {
        uint signature = reader.ReadUInt32BigEndian();
        uint version = reader.ReadUInt32BigEndian();
        if (signature != Signature || version is < 2 or > 4)
        {
            throw new InvalidDataException("Not a Git index of version 2, 3 or 4.");
        }

        return version;
    }

    private static byte[] ReadEntry(GitByteReader reader, uint version, byte[] previousPath, Dictionary<string, string> entries)
    {
        int start = reader.Position;
        reader.Take(StatBytes);
        string objectId = reader.ReadObjectId();
        ushort flags = reader.ReadUInt16BigEndian();
        if (version >= 3 && (flags & ExtendedFlag) != 0)
        {
            reader.Take(2);
        }

        byte[] path = version == 4 ? ReadPrefixCompressedPath(reader, previousPath) : ReadPaddedPath(reader, start);
        if ((flags & StageMask) == 0)
        {
            entries[Encoding.UTF8.GetString(path)] = objectId;
        }

        return path;
    }

    private static byte[] ReadPaddedPath(GitByteReader reader, int entryStart)
    {
        byte[] path = reader.ReadNulTerminated().ToArray();
        int read = reader.Position - entryStart;
        int padded = (read - 1 + 8) & ~7;
        reader.Take(padded - read);
        return path;
    }

    private static byte[] ReadPrefixCompressedPath(GitByteReader reader, byte[] previousPath)
    {
        long strip = reader.ReadOffsetVarint();
        if (strip > previousPath.Length)
        {
            throw new InvalidDataException("An index v4 path strips more than the previous path holds.");
        }

        byte[] suffix = reader.ReadNulTerminated().ToArray();
        return [.. previousPath.AsSpan(0, previousPath.Length - (int)strip), .. suffix];
    }
}
