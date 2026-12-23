using System.Text;

namespace Snip.Gdu.Report.Devices;

/// <summary>
/// Reads the array of <c>struct statfs</c> (64-bit inodes) macOS's <c>getfsstat</c> fills: 2,168 bytes each, holding the
/// type's name at 72, the path mounted on at 88 and the source at 1,112, each ending in a null byte.
/// </summary>
internal static class MacOsMountList
{
    /// <summary>The bytes one mount takes.</summary>
    public const int EntryLength = 2168;

    private const int TypeOffset = 72;
    private const int TypeLength = 16;
    private const int MountPointOffset = 88;
    private const int DeviceOffset = 1112;
    private const int PathLength = 1024;

    /// <summary>Reads the mounts.</summary>
    /// <param name="entries">The filled entries, and nothing after them.</param>
    /// <returns>The mounts in the system's order.</returns>
    public static IReadOnlyList<MountEntry> Decode(ReadOnlySpan<byte> entries)
    {
        List<MountEntry> mounts = [];
        for (ReadOnlySpan<byte> rest = entries; rest.Length >= EntryLength; rest = rest[EntryLength..])
        {
            mounts.Add(new MountEntry(
                TextIn(rest.Slice(DeviceOffset, PathLength)),
                TextIn(rest.Slice(MountPointOffset, PathLength)),
                TextIn(rest.Slice(TypeOffset, TypeLength))));
        }

        return mounts;
    }

    private static string TextIn(ReadOnlySpan<byte> field)
    {
        int end = field.IndexOf((byte)0);
        return Encoding.UTF8.GetString(end < 0 ? field : field[..end]);
    }
}
