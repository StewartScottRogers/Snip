using System.Diagnostics.CodeAnalysis;
using System.IO.Enumeration;

using Snip.Duff.Grouping;
using Snip.Walk;

namespace Snip.Duff;

/// <summary>
/// duff's file system calls on the real disk: <c>lstat</c>, <c>stat</c>, <c>readdir</c> and reading contents. On Windows every
/// call opens the file of exactly the name it is given (<see cref="WindowsExactPath"/>).
/// </summary>
public sealed class DiskDuffFileSystem : IDuffFileSystem, IDuffFileContents
{
    private static readonly EnumerationOptions EveryEntry = new() { AttributesToSkip = 0, IgnoreInaccessible = false, RecurseSubdirectories = false };

    private static readonly Func<string, bool, DuffPathStatus> ReadStatus = SelectStatusForThisPlatform();

    private static readonly Func<string, string> ToDiskPath = SelectPathForThisPlatform();

    /// <inheritdoc/>
    public DuffPathStatus GetStatus(string path, bool followLink) => ReadStatus(ToDiskPath(path), followLink);

    /// <inheritdoc/>
    public IReadOnlyList<string> ListNames(string directory) =>
        [.. new FileSystemEnumerable<string>(ToDiskPath(directory), (ref FileSystemEntry entry) => entry.FileName.ToString(), EveryEntry)];

    /// <inheritdoc/>
    public Stream OpenRead(string path) => File.OpenRead(ToDiskPath(path));

    /// <summary>The status on Windows, which has no named pipes, devices or sockets among its files.</summary>
    internal static DuffPathStatus ReadWindowsStatus(string path, bool followLink)
    {
        FileInfo link = new(path);
        _ = File.GetAttributes(path);
        bool isLink = link.LinkTarget is not null;
        if (isLink && !followLink)
        {
            return new DuffPathStatus(DuffPathKind.SymbolicLink, 0, null);
        }

        FollowedFile followed = new DiskWalkFileSystem().Follow(path);
        DuffFileIdentity identity = new(followed.Identity.FileSystem, followed.Identity.Number);
        if (followed.Attributes.HasFlag(FileAttributes.Directory))
        {
            return new DuffPathStatus(DuffPathKind.Directory, 0, identity);
        }

        FileInfo target = isLink ? (FileInfo)link.ResolveLinkTarget(returnFinalTarget: true)! : link;
        return new DuffPathStatus(DuffPathKind.Regular, target.Length, IsNamedStream(target.Name) ? null : identity);
    }

    // a:s has the identity of a, which would make them copies whatever they hold; a::$DATA is a itself.
    private static bool IsNamedStream(string name) =>
        name.Contains(':', StringComparison.Ordinal) && !name.EndsWith("::$DATA", StringComparison.OrdinalIgnoreCase);

    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Func<string, bool, DuffPathStatus> SelectStatusForThisPlatform() =>
        OperatingSystem.IsWindows() ? ReadWindowsStatus : UnixDuffFileStatus.Read;

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Func<string, string> SelectPathForThisPlatform() =>
        OperatingSystem.IsWindows() ? WindowsExactPath.Of : path => path;
}
