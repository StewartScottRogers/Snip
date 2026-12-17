using Snip.Eza.Git.Index;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.Status;

/// <summary>Gives the staged column: what changed between HEAD's tree and the index for one path. Renames are not detected, as eza does not.</summary>
internal static class GitHeadIndexComparer
{
    private const uint TypeMask = 0xF000;

    /// <summary>Compares HEAD's entry for a path with the index's stage 0 entry.</summary>
    /// <param name="head">HEAD's entry, or <see langword="null"/> when HEAD has no such path.</param>
    /// <param name="index">The index's entry, or <see langword="null"/> when the index has no such path.</param>
    /// <returns>The staged column's status.</returns>
    public static GitStatusCode Compare(GitTreeFile? head, GitIndexEntry? index)
    {
        if (head is null)
        {
            return index is null ? GitStatusCode.Unmodified : GitStatusCode.New;
        }

        return index is null ? GitStatusCode.Deleted : CompareEntries(head, index);
    }

    private static GitStatusCode CompareEntries(GitTreeFile head, GitIndexEntry index)
    {
        uint headMode = (uint)head.Mode;
        if ((headMode & TypeMask) != (index.Mode & TypeMask))
        {
            return GitStatusCode.TypeChange;
        }

        return headMode == index.Mode && string.Equals(head.BlobId, index.BlobId, StringComparison.Ordinal) ? GitStatusCode.Unmodified : GitStatusCode.Modified;
    }
}
