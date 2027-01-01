using Snip.Walk;

namespace Snip.Diff;

/// <summary>What a name in a directory leads to.</summary>
internal enum DiffEntryKind
{
    /// <summary>A directory.</summary>
    Directory,

    /// <summary>A regular file.</summary>
    File,

    /// <summary>A named pipe.</summary>
    Fifo,

    /// <summary>A socket.</summary>
    Socket,

    /// <summary>A character device.</summary>
    CharacterDevice,

    /// <summary>A block device.</summary>
    BlockDevice,

    /// <summary>A symbolic link, which only <c>--no-dereference</c> sees.</summary>
    SymbolicLink,
}

/// <summary>What a path leads to; a link only under <c>--no-dereference</c>.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Identity">Which one it is, to find a directory that holds itself.</param>
/// <param name="Length">A file's length; 0 for anything else.</param>
internal readonly record struct DiffEntry(DiffEntryKind Kind, FileIdentity Identity, long Length)
{
    private const int TypeMask = 0xF000;

    private static readonly Dictionary<int, DiffEntryKind> KindsByType = new()
    {
        [0x1000] = DiffEntryKind.Fifo,
        [0x2000] = DiffEntryKind.CharacterDevice,
        [0x4000] = DiffEntryKind.Directory,
        [0x6000] = DiffEntryKind.BlockDevice,
        [0xC000] = DiffEntryKind.Socket,
    };

    private static readonly Dictionary<DiffEntryKind, string> KindWords = new()
    {
        [DiffEntryKind.Directory] = "directory",
        [DiffEntryKind.Fifo] = "fifo",
        [DiffEntryKind.Socket] = "socket",
        [DiffEntryKind.CharacterDevice] = "character special file",
        [DiffEntryKind.BlockDevice] = "block special file",
        [DiffEntryKind.SymbolicLink] = "symbolic link",
    };

    /// <summary>The kind a Unix mode gives.</summary>
    /// <param name="mode">The mode's bits.</param>
    /// <returns>The kind; a file for a type that has no other.</returns>
    public static DiffEntryKind KindOfMode(int mode) => KindsByType.GetValueOrDefault(mode & TypeMask, DiffEntryKind.File);

    /// <summary>Gets the words diff names the kind by.</summary>
    public string Words => Kind == DiffEntryKind.File ? FileWords : KindWords[Kind];

    private string FileWords => Length == 0 ? "regular empty file" : "regular file";
}
