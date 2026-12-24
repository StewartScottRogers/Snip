using System.Diagnostics.CodeAnalysis;
using System.Text;
using Snip.Eza.Git.Index;
using Snip.Eza.Git.Objects;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Git.Status;

/// <summary>
/// Gives the unstaged column for a tracked file or link: what changed between its index entry and the working tree. A file whose
/// size and modification time match the index is unmodified; otherwise its bytes are hashed as a blob, with no line
/// ending filter, and no filter program is run.
/// </summary>
/// <param name="comparesExecutableBit">Whether core.filemode is on, so that a file made executable or no longer so is modified.</param>
/// <param name="hasLinks">Whether core.symlinks is on, so that a link checked out as a file holding its target is changed.</param>
internal sealed class GitIndexWorkTreeComparer(bool comparesExecutableBit, bool hasLinks)
{
    /// <summary>The bits of a mode that hold the type.</summary>
    public const uint TypeMask = 0xF000;

    /// <summary>The type of a submodule.</summary>
    public const uint SubmoduleType = 0xE000;

    private const uint SymbolicLinkType = 0xA000;
    private const uint OwnerExecuteBit = 0x40;

    /// <summary>Compares an index entry with what is on disk.</summary>
    /// <param name="entry">The index's stage 0 entry, which is not a submodule's.</param>
    /// <param name="onDisk">What stands at its path, or <see langword="null"/> for nothing.</param>
    /// <returns>The unstaged column's status.</returns>
    public GitStatusCode Compare(GitIndexEntry entry, FileSystemInfo? onDisk)
    {
        if (onDisk?.LinkTarget is string target)
        {
            return CompareLink(entry, target);
        }

        // Not a short-circuiting "and": only Linux and macOS have files that are neither a file nor a directory.
        bool isFile = onDisk is FileInfo & !SystemRegularFile.IsSpecial(onDisk?.FullName);
        if (isFile)
        {
            return CompareFile(entry, new FileInfo(onDisk!.FullName));
        }

        return IsInUnreachableFolder(entry.Path) ? GitStatusCode.Unmodified : GitStatusCode.Deleted;
    }

    private static bool IsLink(GitIndexEntry entry) => (entry.Mode & TypeMask) == SymbolicLinkType;

    private static GitStatusCode CompareLink(GitIndexEntry entry, string target)
    {
        if (!IsLink(entry))
        {
            return GitStatusCode.TypeChange;
        }

        string text = target.Replace(Path.DirectorySeparatorChar, '/');
        bool isSame = new[] { target, text }.Any(form => GitObjectHasher.HashBlob(Encoding.UTF8.GetBytes(form)) == entry.BlobId);
        return isSame ? GitStatusCode.Unmodified : GitStatusCode.Modified;
    }

    // A folder whose name is not UTF-8 reads as holding U+FFFD, and .NET cannot open it on Linux and macOS, so nothing tells what is in it.
    private static bool IsInUnreachableFolder(string path) => GitPath.Split(path).Directory.Contains('\uFFFD', StringComparison.Ordinal);

    private static bool MatchesIndexStat(GitIndexEntry entry, FileInfo file)
    {
        long ticks = file.LastWriteTimeUtc.Ticks - DateTime.UnixEpoch.Ticks;
        long seconds = ticks / TimeSpan.TicksPerSecond;
        long nanoseconds = ticks % TimeSpan.TicksPerSecond * 100;
        return entry.Size == (uint)file.Length && entry.ModifiedSeconds == seconds && entry.ModifiedNanoseconds / 100 == nanoseconds / 100;
    }

    private GitStatusCode CompareFile(GitIndexEntry entry, FileInfo file)
    {
        // On Linux and macOS .NET lists a file whose name is not UTF-8 but cannot reach it, so nothing tells that it changed.
        if (!file.Exists)
        {
            return GitStatusCode.Unmodified;
        }

        if (IsLink(entry))
        {
            return CompareWithLink(entry, file);
        }

        return HasSameExecutableBit(entry, file) && HoldsContentOf(entry, file) ? GitStatusCode.Unmodified : GitStatusCode.Modified;
    }

    private GitStatusCode CompareWithLink(GitIndexEntry entry, FileInfo file) =>
        !hasLinks && HoldsContentOf(entry, file) ? GitStatusCode.Unmodified : GitStatusCode.TypeChange;

    private bool HasSameExecutableBit(GitIndexEntry entry, FileInfo file) =>
        !comparesExecutableBit || IsExecutable(file) == ((entry.Mode & OwnerExecuteBit) != 0);

    private static bool HoldsContentOf(GitIndexEntry entry, FileInfo file) =>
        MatchesIndexStat(entry, file) || GitObjectHasher.HashFile(file.FullName) == entry.BlobId;

    // Windows files have no such bit, so there git takes each as not executable.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static bool IsExecutable(FileInfo file) => !OperatingSystem.IsWindows() && file.UnixFileMode.HasFlag(UnixFileMode.UserExecute);
}
