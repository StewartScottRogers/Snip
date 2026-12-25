using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Snip.Gdu.Scanner.Windows;

/// <summary>
/// What a Windows directory holds about one of its entries. It is read from the directory, so an entry this user may not open is told too.
/// </summary>
/// <param name="Name">The entry's own name, whichever way the path spelled it: in other letter case, or as its 8.3 short name.</param>
/// <param name="ReparseTag">The tag; it means nothing unless the entry is a reparse point.</param>
internal sealed record HeldDirectoryEntry(string Name, uint ReparseTag)
{
    // Of a WIN32_FIND_DATAW, whose dwReserved0 is the tag of a reparse point.
    private const int FindDataLength = 592;
    private const int ReparseTagOffset = 36;
    private const int NameOffset = 44;
    private const int NameLength = 260 * sizeof(char);
    private const nint InvalidHandle = -1;

    /// <summary>Finds the entry at a path.</summary>
    /// <param name="fullPath">The absolute path.</param>
    /// <returns>The entry, or <see langword="null"/> when nothing is there or its directory may not be listed.</returns>
    public static HeldDirectoryEntry? Find(string fullPath)
    {
        byte[] found = new byte[FindDataLength];
        nint search = FindFirstFileW(MountPoints.Verbatim(fullPath), found);
        if (search == InvalidHandle)
        {
            return null;
        }

        _ = FindClose(search);
        ReadOnlySpan<char> name = MemoryMarshal.Cast<byte, char>(found.AsSpan(NameOffset, NameLength));
        return new HeldDirectoryEntry(new string(name[..name.IndexOf('\0')]), BinaryPrimitives.ReadUInt32LittleEndian(found.AsSpan(ReparseTagOffset)));
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint FindFirstFileW(string path, [Out] byte[] found);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern int FindClose(nint search);
}
