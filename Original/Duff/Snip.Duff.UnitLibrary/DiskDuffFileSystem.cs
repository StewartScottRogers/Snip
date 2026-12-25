using System.Diagnostics.CodeAnalysis;
using System.IO.Enumeration;

using Snip.Duff.Grouping;
using Snip.UnixPaths;
using Snip.Walk;

namespace Snip.Duff;

/// <summary>
/// duff's file system calls on the real disk: <c>lstat</c>, <c>stat</c>, <c>readdir</c> and reading contents. On Windows every
/// call opens the file of exactly the name it is given (<see cref="WindowsExactPath"/>). On Linux and macOS names and
/// paths are bytes, held by <see cref="PathBytes"/> (ADR-0447).
/// </summary>
public sealed class DiskDuffFileSystem : IDuffFileSystem, IDuffFileContents
{
    private static readonly EnumerationOptions EveryEntry = new() { AttributesToSkip = 0, IgnoreInaccessible = false, RecurseSubdirectories = false };

    private static readonly Func<string, bool, DuffPathStatus> ReadStatus = SelectStatusForThisPlatform();

    private static readonly Func<string, IReadOnlyList<string>> ReadNames = SelectNamesForThisPlatform();

    private static readonly Func<string, Stream> OpenFile = SelectOpenForThisPlatform();

    /// <inheritdoc/>
    public DuffPathStatus GetStatus(string path, bool followLink) => ReadStatus(path, followLink);

    /// <inheritdoc/>
    public IReadOnlyList<string> ListNames(string directory) => ReadNames(directory);

    /// <inheritdoc/>
    public Stream OpenRead(string path) => OpenFile(path);

    /// <summary>The status on Windows, which has no named pipes, devices or sockets among its files.</summary>
    internal static DuffPathStatus ReadWindowsStatus(string name, bool followLink)
    {
        string path = WindowsExactPath.Of(name);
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

    private static IReadOnlyList<string> ReadWindowsNames(string directory) =>
        [.. new FileSystemEnumerable<string>(WindowsExactPath.Of(directory), (ref FileSystemEntry entry) => entry.FileName.ToString(), EveryEntry)];

    // a:s has the identity of a, which would make them copies whatever they hold; a::$DATA is a itself.
    private static bool IsNamedStream(string name) =>
        name.Contains(':', StringComparison.Ordinal) && !name.EndsWith("::$DATA", StringComparison.OrdinalIgnoreCase);

    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Func<string, bool, DuffPathStatus> SelectStatusForThisPlatform() =>
        OperatingSystem.IsWindows() ? ReadWindowsStatus : UnixDuffFileStatus.Read;

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Func<string, IReadOnlyList<string>> SelectNamesForThisPlatform() =>
        OperatingSystem.IsWindows() ? ReadWindowsNames : directory => [.. UnixFiles.NamesIn(directory).Select(entry => entry.Name)];

    // .NET would work out the full path of a relative one, and read the working directory with U+FFFD in it.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Func<string, Stream> SelectOpenForThisPlatform() =>
        OperatingSystem.IsWindows() ? path => File.OpenRead(WindowsExactPath.Of(path)) : UnixFiles.OpenFile;
}
