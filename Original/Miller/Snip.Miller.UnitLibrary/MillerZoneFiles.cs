using System.Buffers.Binary;
using System.Text;

namespace Snip.Miller;

/// <summary>
/// Reads one zone's file from a tz database: a folder, or a zip whose entries are stored uncompressed, as Go's <c>time</c>
/// package reads one. The names and the database are untrusted: a name that could leave the database is refused, as are
/// network paths and Windows devices; only a file with a length is opened, so never a pipe or a device; and no read is
/// longer than <see cref="LargestFileLength"/>.
/// </summary>
/// <param name="onWindows">Whether this is Windows, where some names are devices in every folder.</param>
/// <param name="readLink">Gives the target a path links to, or <see langword="null"/>; without it the disk is asked.</param>
internal sealed class MillerZoneFiles(bool onWindows, Func<string, string?>? readLink = null)
{
    /// <summary>The longest zone file, zip entry or zip directory read, Go's limit for a zone's file.</summary>
    public const int LargestFileLength = 10 * 1024 * 1024;

    /// <summary>The longest zip opened.</summary>
    private const long LargestZipLength = 64 * 1024 * 1024;

    private const int EndRecordLength = 22;

    private const int DirectoryEntryLength = 46;

    private const int LocalHeaderLength = 30;

    /// <summary>The most links followed from a name to its file.</summary>
    private const int LargestLinkCount = 16;

    private readonly Func<string, string?> readLink = readLink ?? (path => new FileInfo(path).LinkTarget);

    private static readonly HashSet<string> Devices = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "CLOCK$", "CONIN$", "CONOUT$",
        "COM0", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "COM\u00b9", "COM\u00b2", "COM\u00b3",
        "LPT0", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9", "LPT\u00b9", "LPT\u00b2", "LPT\u00b3",
    };

    /// <summary>
    /// Tells whether a name stays inside a database. Go refuses one that starts with a separator or holds <c>..</c>; snip also
    /// refuses a <c>:</c>, as in a drive letter, and a NUL, and on Windows a device name.
    /// </summary>
    /// <param name="name">The zone name.</param>
    /// <returns>Whether it may be looked for.</returns>
    public bool IsZoneName(string name) => IsRelativeName(name) && !this.NamesADevice(name);

    private static bool IsRelativeName(string name) =>
        name.Length > 0
        && name[0] is not ('/' or '\\')
        && !name.Contains("..", StringComparison.Ordinal)
        && name.AsSpan().IndexOfAny('\0', ':') < 0;

    /// <summary>Reads a zone's file from the database at <paramref name="database"/>, a zip when its name ends in <c>.zip</c>.</summary>
    /// <param name="database">The folder or zip.</param>
    /// <param name="name">The zone name.</param>
    /// <returns>The bytes, or <see langword="null"/> when there is no such zone or it cannot be read.</returns>
    public byte[]? Read(string database, string name)
    {
        if (!this.IsZoneName(name) || IsNetworkPath(database) || this.NamesADevice(database))
        {
            return null;
        }

        try
        {
            return database.Length > 4 && database.EndsWith(".zip", StringComparison.Ordinal)
                ? ReadFromZip(database, name)
                : ReadFile(database.TrimEnd('/', '\\') + "/" + name);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>A path that starts with two separators names another computer or, on Windows, a device or a pipe.</summary>
    private static bool IsNetworkPath(string path) => path.Length > 1 && !path.AsSpan(0, 2).ContainsAnyExcept('/', '\\');

    private bool NamesADevice(string path) =>
        onWindows && path.Split('/', '\\').Any(part => Devices.Contains(part.Split('.', ':')[0].TrimEnd(' ')));

    /// <summary>
    /// The file a path leads to, when it is a file whose length is from 1 to <paramref name="largestLength"/>. Pipes and devices
    /// have no length.
    /// </summary>
    private FileInfo? FileWithin(string path, long largestLength) =>
        this.LinkedFile(path) is { Exists: true } file && file.Length > 0 && file.Length <= largestLength ? file : null;

    /// <summary>What a path leads to through at most <see cref="LargestLinkCount"/> links, none of them to a network path.</summary>
    private FileInfo? LinkedFile(string path)
    {
        FileInfo file = new(path);
        for (int links = 0; this.readLink(file.FullName) is { } target; links++)
        {
            if (links == LargestLinkCount || IsNetworkPath(target))
            {
                return null;
            }

            file = new FileInfo(Path.GetFullPath(target, Path.GetDirectoryName(file.FullName)!));
        }

        return file;
    }

    private byte[]? ReadFile(string path)
    {
        if (FileWithin(path, LargestFileLength) is not { } file)
        {
            return null;
        }

        using FileStream stream = file.OpenRead();
        return ReadAt(stream, 0, file.Length);
    }

    /// <summary>The bytes at a place in a file, or <see langword="null"/> when it does not hold them all or they are too many.</summary>
    private static byte[]? ReadAt(FileStream stream, long offset, long length)
    {
        if (length > LargestFileLength || offset < 0 || offset > stream.Length - length)
        {
            return null;
        }

        byte[] bytes = new byte[length];
        stream.Position = offset;
        stream.ReadExactly(bytes);
        return bytes;
    }

    /// <summary>Go finds the directory from the zip's last 22 bytes, so a zip with a comment is no database.</summary>
    private byte[]? ReadFromZip(string path, string name)
    {
        if (FileWithin(path, LargestZipLength) is not { } file)
        {
            return null;
        }

        using FileStream stream = file.OpenRead();
        if (ReadAt(stream, stream.Length - EndRecordLength, EndRecordLength) is not { } end || UInt32(end, 0) != 0x06054b50
            || ReadAt(stream, UInt32(end, 16), UInt32(end, 12)) is not { } directory)
        {
            return null;
        }

        return ReadEntry(stream, directory, UInt16(end, 10), Encoding.UTF8.GetBytes(name));
    }

    private static byte[]? ReadEntry(FileStream stream, byte[] directory, int entries, byte[] name)
    {
        int at = 0;
        for (int entry = 0; entry < entries && IsEntryAt(directory, at); entry++)
        {
            int nameLength = UInt16(directory, at + 28);
            if (IsNamed(directory.AsSpan(at + DirectoryEntryLength), nameLength, name))
            {
                bool isStored = UInt16(directory, at + 10) == 0;
                return isStored ? ReadStored(stream, UInt32(directory, at + 42), UInt32(directory, at + 24), name) : null;
            }

            at += DirectoryEntryLength + nameLength + UInt16(directory, at + 30) + UInt16(directory, at + 32);
        }

        return null;
    }

    private static bool IsEntryAt(byte[] directory, int at) =>
        at <= directory.Length - DirectoryEntryLength && UInt32(directory, at) == 0x02014b50;

    private static bool IsNamed(ReadOnlySpan<byte> rest, int nameLength, byte[] name) =>
        rest.Length >= nameLength && rest[..nameLength].SequenceEqual(name);

    /// <summary>The data of a stored entry, when its local header says the same name and method.</summary>
    private static byte[]? ReadStored(FileStream stream, long offset, long length, byte[] name)
    {
        if (ReadAt(stream, offset, LocalHeaderLength + name.Length) is not { } header || UInt32(header, 0) != 0x04034b50
            || UInt16(header, 8) != 0 || UInt16(header, 26) != name.Length || !header.AsSpan(LocalHeaderLength).SequenceEqual(name))
        {
            return null;
        }

        return ReadAt(stream, offset + header.Length + UInt16(header, 28), length);
    }

    private static int UInt16(byte[] bytes, int at) => BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(at));

    private static long UInt32(byte[] bytes, int at) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at));
}
