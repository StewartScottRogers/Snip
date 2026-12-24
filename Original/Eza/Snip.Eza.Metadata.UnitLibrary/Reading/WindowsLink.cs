using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads a Windows symbolic link, junction or volume mount point: the target it stores and what it finally leads to. .NET's
/// <see cref="FileSystemInfo.LinkTarget"/> cuts four characters off every absolute target, so that a mounted volume loses its <c>\\?\</c>
/// and a junction made without <c>\??\</c> the start of its path, and throws on a target shorter than that.
/// </summary>
internal static class WindowsLink
{
    private const uint GetReparsePoint = 0x000900A8;
    private const uint SymbolicLinkTag = 0xA000000C;
    private const uint JunctionTag = 0xA0000003;

    // The most Windows stores in one link.
    private const int MaximumReparseDataLength = 16 * 1024;

    // Where the names start in a REPARSE_DATA_BUFFER; a symbolic link has four bytes of flags before them.
    private const int JunctionNamesStart = 16;
    private const int SymbolicLinkNamesStart = 20;

    private const string NativePrefix = @"\??\";
    private const string VerbatimPrefix = @"\\?\";
    private const string VerbatimNetworkPrefix = @"\\?\UNC\";
    private const string NetworkPrefix = @"\\";

    // From here on Windows reads a path only in its \\?\ form.
    private const int LongPathLength = 248;

    // Measured: a target of 259 characters with its \\?\ is printed without it, one of 260 with it.
    private const int LongTargetLength = 260;

    /// <summary>Reads the target a link stores, as eza 0.23.5 prints it (<see cref="Shown"/>).</summary>
    /// <param name="path">The link's path.</param>
    /// <returns>The target, or <see langword="null"/> when there is no link there or it cannot be read.</returns>
    public static string? ReadText(string path)
    {
        using SafeFileHandle handle = WindowsEntryHandle.OpenItself(Asked(path));
        byte[] data = new byte[MaximumReparseDataLength];
        return !handle.IsInvalid && DeviceIoControl(handle, GetReparsePoint, 0, 0, data, data.Length, out _, 0) ? StoredTarget(data) : null;
    }

    /// <summary>
    /// Reads what a link finally leads to, through any chain of links. Measured: the target is followed as a path, so a junction to a
    /// file, which Windows itself does not follow, leads to that file.
    /// </summary>
    /// <param name="path">The link's path.</param>
    /// <returns>The metadata, or <see langword="null"/> when there is no link there, or it is broken or loops.</returns>
    public static EntryMetadata? ReadTarget(string path)
    {
        if (ReadText(path) is not { } text)
        {
            return null;
        }

        // Only the root of a drive has no directory, and that is no link.
        string directory = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(path))!;
        using SafeFileHandle handle = WindowsEntryHandle.OpenTarget(Asked(Path.Combine(directory, text)));
        return WindowsEntryHandle.InformationOf(handle) is { } information ? MetadataOf(information) : null;
    }

    /// <summary>
    /// Returns a stored target as eza 0.23.5 prints it. Measured: <c>\??\</c> becomes <c>\\?\</c>, which is dropped before a drive, and
    /// with <c>UNC</c> before a network share, when the path is short and Windows would leave what remains as it is; so it stays before
    /// a mounted volume, a path with <c>..</c> or a name that ends in a dot. A target stored without <c>\??\</c> is printed as stored.
    /// </summary>
    /// <param name="stored">The target as the link stores it.</param>
    /// <returns>The target as printed.</returns>
    internal static string Shown(string stored)
    {
        if (!stored.StartsWith(NativePrefix, StringComparison.Ordinal))
        {
            return stored;
        }

        string verbatim = VerbatimPrefix + stored[NativePrefix.Length..];
        string plain = WithoutVerbatimPrefix(verbatim);
        return verbatim.Length < LongTargetLength && !plain.Contains('\0') && Path.GetFullPath(plain) == plain ? plain : verbatim;
    }

    /// <summary>Returns a full path in the form that Windows does not limit in length.</summary>
    /// <param name="fullPath">The full path, in that form already or not.</param>
    /// <returns>The path after <c>\\?\</c>.</returns>
    internal static string Extended(string fullPath)
    {
        if (fullPath.StartsWith(VerbatimPrefix, StringComparison.Ordinal))
        {
            return fullPath;
        }

        return fullPath.StartsWith(NetworkPrefix, StringComparison.Ordinal) ? VerbatimNetworkPrefix + fullPath[NetworkPrefix.Length..] : VerbatimPrefix + fullPath;
    }

    /// <summary>Drops <c>\\?\</c> before a drive, and with <c>UNC</c> before a network share; any other path is returned as it is.</summary>
    /// <param name="verbatim">The path.</param>
    /// <returns>The path without the prefix.</returns>
    internal static string WithoutVerbatimPrefix(string verbatim)
    {
        if (verbatim.StartsWith(VerbatimNetworkPrefix, StringComparison.Ordinal))
        {
            return NetworkPrefix + verbatim[VerbatimNetworkPrefix.Length..];
        }

        return verbatim.StartsWith(VerbatimPrefix, StringComparison.Ordinal) && verbatim.AsSpan(VerbatimPrefix.Length) is [_, ':', '\\', ..] ? verbatim[VerbatimPrefix.Length..] : verbatim;
    }

    /// <summary>
    /// Returns the target in a link's reparse data. Its offset and length stand after the tag and the data's length; the name after them is
    /// only for show.
    /// </summary>
    /// <param name="data">The bytes of a <c>REPARSE_DATA_BUFFER</c>.</param>
    /// <returns>The target as printed, or <see langword="null"/> for what is neither a symbolic link nor a junction, as a file kept in the cloud.</returns>
    internal static string? StoredTarget(ReadOnlySpan<byte> data)
    {
        int? namesStart = BinaryPrimitives.ReadUInt32LittleEndian(data) switch
        {
            SymbolicLinkTag => SymbolicLinkNamesStart,
            JunctionTag => JunctionNamesStart,
            _ => null,
        };
        if (namesStart is not int start)
        {
            return null;
        }

        int offset = BinaryPrimitives.ReadUInt16LittleEndian(data[8..]);
        int length = BinaryPrimitives.ReadUInt16LittleEndian(data[10..]);
        return Shown(new string(MemoryMarshal.Cast<byte, char>(data.Slice(start + offset, length))));
    }

    private static EntryMetadata MetadataOf(ReadOnlySpan<byte> information)
    {
        FileAttributes attributes = (FileAttributes)BinaryPrimitives.ReadUInt32LittleEndian(information);
        bool isDirectory = attributes.HasFlag(FileAttributes.Directory);
        long length = ((long)BinaryPrimitives.ReadUInt32LittleEndian(information[32..]) << 32) | BinaryPrimitives.ReadUInt32LittleEndian(information[36..]);
        DateTimeOffset modified = TimeAt(information[20..]);
        return new EntryMetadata(isDirectory ? EntryKind.Directory : EntryKind.File, isDirectory ? 0 : length)
        {
            Modified = modified,
            Accessed = TimeAt(information[12..]),
            Changed = modified,
            Created = TimeAt(information[4..]),
            WindowsAttributes = attributes,
        };
    }

    private static DateTimeOffset TimeAt(ReadOnlySpan<byte> fileTime) => DateTime.FromFileTimeUtc(BinaryPrimitives.ReadInt64LittleEndian(fileTime));

    private static string Asked(string path)
    {
        string full = Path.GetFullPath(path);
        return full.Length < LongPathLength ? path : Extended(full);
    }

    [DllImport("kernel32", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(
        SafeFileHandle file, uint code, nint input, int inputLength, [Out] byte[] output, int outputLength, out int returned, nint overlapped);
}
