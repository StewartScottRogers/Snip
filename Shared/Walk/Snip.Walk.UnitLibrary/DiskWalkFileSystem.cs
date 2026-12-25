using System.Diagnostics.CodeAnalysis;
using System.IO.Enumeration;

namespace Snip.Walk;

/// <summary>Answers <see cref="IWalkFileSystem"/> from the real disk.</summary>
/// <param name="listsAsRust">
/// Whether Windows lists a folder as fd and ripgrep do, which keeps a space at the end of its name (<see cref="ListedPath"/>).
/// Otherwise it lists the folder it opens by that name, as fzf does: <c>e</c> for <c>e␠</c>. It changes nothing elsewhere.
/// </param>
public sealed class DiskWalkFileSystem(bool listsAsRust) : IWalkFileSystem
{
    private static readonly EnumerationOptions EveryEntry = new() { AttributesToSkip = 0, IgnoreInaccessible = false };

    private static readonly Func<string, FollowedFile> FollowPath = SelectForThisPlatform();

    /// <summary>Creates one that lists the folder Windows opens by the name given.</summary>
    public DiskWalkFileSystem()
        : this(listsAsRust: false)
    {
    }

    /// <inheritdoc/>
    public DirectoryItem Describe(string path)
    {
        FileAttributes attributes = File.GetAttributes(path);
        return new DirectoryItem(Path.GetFileName(Path.TrimEndingDirectorySeparator(path)), attributes, IsLink(path, attributes));
    }

    /// <inheritdoc/>
    public FollowedFile Follow(string path) => FollowPath(path);

    /// <inheritdoc/>
    public IEnumerable<DirectoryItem> List(string path) =>
        new FileSystemEnumerable<DirectoryItem>(listsAsRust ? ListedPath.OfFolder(path) : ListedPath.OfPlainPath(path), ToItem, EveryEntry);

    private static DirectoryItem ToItem(ref FileSystemEntry entry)
    {
        FileAttributes attributes = entry.Attributes;
        return new DirectoryItem(entry.FileName.ToString(), attributes, IsLink(entry.ToFullPath(), attributes));
    }

    // Windows also marks cloud placeholders and other non-links as reparse points; only a link has a target.
    private static bool IsLink(string path, FileAttributes attributes) =>
        attributes.HasFlag(FileAttributes.ReparsePoint) && new FileInfo(path).LinkTarget is not null;

    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Func<string, FollowedFile> SelectForThisPlatform() =>
        OperatingSystem.IsWindows() ? WindowsFollowedFile.Read : UnixFollowedFile.Read;
}
