namespace Snip.Eza.Metadata.Reading;

/// <summary>Turns a <see cref="UnixRawStatus"/> into the <see cref="EntryMetadata"/> eza shows on Linux and macOS.</summary>
internal static class UnixEntryMetadataBuilder
{
    private const int FileTypeMask = 0xF000;
    private const int PermissionMask = 0xFFF;
    private const long BlockLength = 512;

    private static readonly Dictionary<int, EntryKind> Kinds = new()
    {
        [0x4000] = EntryKind.Directory,
        [0xA000] = EntryKind.Symlink,
        [0x1000] = EntryKind.Pipe,
        [0xC000] = EntryKind.Socket,
        [0x2000] = EntryKind.CharacterDevice,
        [0x6000] = EntryKind.BlockDevice,
    };

    /// <summary>Builds the metadata of one entry.</summary>
    /// <param name="status">What <c>lstat</c> gave.</param>
    /// <param name="names">Looks up the owners' names.</param>
    /// <param name="isMacOs">Whether <see cref="UnixRawStatus.DeviceNumber"/> uses macOS's encoding rather than Linux's.</param>
    /// <returns>The entry's metadata, with <see cref="EntryMetadata.WindowsAttributes"/> null.</returns>
    public static EntryMetadata Build(UnixRawStatus status, IAccountNames names, bool isMacOs)
    {
        EntryKind kind = Kinds.GetValueOrDefault(status.Mode & FileTypeMask, EntryKind.File);
        (int major, int minor) = isMacOs ? MacOsDevice(status.DeviceNumber) : LinuxDevice(status.DeviceNumber);
        bool isDevice = kind is EntryKind.CharacterDevice or EntryKind.BlockDevice;
        return new EntryMetadata(kind, status.Size)
        {
            Modified = status.Modified,
            Accessed = status.Accessed,
            Changed = status.Changed,
            Created = status.Created,
            UnixMode = (UnixFileMode)(status.Mode & PermissionMask),
            LinkCount = status.LinkCount,
            Inode = status.Inode,
            AllocatedBytes = status.Blocks * BlockLength,
            UserId = status.UserId,
            UserName = names.UserName(status.UserId),
            GroupId = status.GroupId,
            GroupName = names.GroupName(status.GroupId),
            DeviceMajor = isDevice ? major : 0,
            DeviceMinor = isDevice ? minor : 0,
        };
    }

    /// <summary>Splits a Linux <c>dev_t</c> as glibc's <c>major</c> and <c>minor</c> do.</summary>
    internal static (int Major, int Minor) LinuxDevice(ulong device) =>
        ((int)(((device >> 8) & 0xFFF) | ((device >> 32) & 0xFFFFF000)), (int)((device & 0xFF) | ((device >> 12) & 0xFFFFFF00)));

    /// <summary>Splits a macOS <c>dev_t</c> as its <c>major</c> and <c>minor</c> macros do.</summary>
    internal static (int Major, int Minor) MacOsDevice(ulong device) => ((int)((device >> 24) & 0xFF), (int)(device & 0xFFFFFF));
}
