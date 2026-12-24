using System.Diagnostics.CodeAnalysis;
using System.IO.Enumeration;

using Snip.Duff.Grouping;
using Snip.Walk;

namespace Snip.Duff;

/// <summary>duff's file system calls on the real disk: <c>lstat</c>, <c>stat</c>, <c>readdir</c> and reading contents.</summary>
public sealed class DiskDuffFileSystem : IDuffFileSystem, IDuffFileContents
{
    private static readonly EnumerationOptions EveryEntry = new() { AttributesToSkip = 0, IgnoreInaccessible = false, RecurseSubdirectories = false };

    private static readonly Func<string, bool, DuffPathStatus> ReadStatus = SelectForThisPlatform();

    /// <inheritdoc/>
    public DuffPathStatus GetStatus(string path, bool followLink) => ReadStatus(path, followLink);

    /// <inheritdoc/>
    public IReadOnlyList<string> ListNames(string directory) =>
        [.. new FileSystemEnumerable<string>(directory, (ref FileSystemEntry entry) => entry.FileName.ToString(), EveryEntry)];

    /// <inheritdoc/>
    public Stream OpenRead(string path) => File.OpenRead(path);

    /// <summary>The status on Windows, which has no named pipes, devices or sockets among its files.</summary>
    internal static DuffPathStatus ReadWindowsStatus(string path, bool followLink)
    {
        if (path.AsSpan().Trim(' ').IsEmpty)
        {
            // Windows drops trailing spaces and finds no path; .NET throws an ArgumentException instead.
            throw new FileNotFoundException();
        }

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
        return new DuffPathStatus(DuffPathKind.Regular, target.Length, identity);
    }

    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Func<string, bool, DuffPathStatus> SelectForThisPlatform() =>
        OperatingSystem.IsWindows() ? ReadWindowsStatus : UnixDuffFileStatus.Read;
}
