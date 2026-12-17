using System.Text;
using Snip.Eza.Git.Index;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.Status;

/// <summary>
/// Gives the unstaged column for a tracked path: what changed between its index entry and the working tree. A file whose
/// size and modification time match the index is unmodified; otherwise its bytes are hashed as a blob, with no line
/// ending filter. The file mode's executable bit is not compared.
/// </summary>
internal static class GitIndexWorkTreeComparer
{
    private const uint TypeMask = 0xF000;
    private const uint SymbolicLinkType = 0xA000;
    private const uint GitlinkType = 0xE000;

    /// <summary>Compares an index entry with the file at <paramref name="fullPath"/>.</summary>
    /// <param name="entry">The index's stage 0 entry.</param>
    /// <param name="fullPath">The entry's full path in the working tree.</param>
    /// <returns>The unstaged column's status.</returns>
    public static GitStatusCode Compare(GitIndexEntry entry, string fullPath)
    {
        uint type = entry.Mode & TypeMask;
        if (type == GitlinkType)
        {
            return Directory.Exists(fullPath) ? GitStatusCode.Unmodified : GitStatusCode.Deleted;
        }

        FileInfo file = new(fullPath);
        if (!file.Exists)
        {
            return GitStatusCode.Deleted;
        }

        return CompareFile(entry, file, type == SymbolicLinkType);
    }

    private static GitStatusCode CompareFile(GitIndexEntry entry, FileInfo file, bool indexHoldsLink)
    {
        if (file.LinkTarget is string target)
        {
            return indexHoldsLink ? CompareBlob(entry, Encoding.UTF8.GetBytes(target), GitStatusCode.Modified) : GitStatusCode.TypeChange;
        }

        // A symbolic link checked out as a plain file holding its target (core.symlinks false) is unmodified while
        // the file still holds that target.
        GitStatusCode changed = indexHoldsLink ? GitStatusCode.TypeChange : GitStatusCode.Modified;
        return MatchesIndexStat(entry, file) ? GitStatusCode.Unmodified : CompareBlob(entry, File.ReadAllBytes(file.FullName), changed);
    }

    private static GitStatusCode CompareBlob(GitIndexEntry entry, byte[] content, GitStatusCode changed) =>
        GitObjectHasher.HashBlob(content) == entry.BlobId ? GitStatusCode.Unmodified : changed;

    private static bool MatchesIndexStat(GitIndexEntry entry, FileInfo file)
    {
        long ticks = file.LastWriteTimeUtc.Ticks - DateTime.UnixEpoch.Ticks;
        long seconds = ticks / TimeSpan.TicksPerSecond;
        long nanoseconds = ticks % TimeSpan.TicksPerSecond * 100;
        return entry.Size == (uint)file.Length && entry.ModifiedSeconds == seconds && entry.ModifiedNanoseconds == nanoseconds;
    }
}
