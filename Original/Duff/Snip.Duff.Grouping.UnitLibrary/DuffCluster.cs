namespace Snip.Duff.Grouping;

/// <summary>One cluster of files with identical contents, in duff's reporting order.</summary>
/// <param name="Index">The cluster's 1-based number, as duff's <c>%i</c> header shows it.</param>
/// <param name="Files">The files, the first one met first.</param>
/// <param name="Digest">The first file's digest when <see cref="DuffGroupingOptions.IncludeDigest"/> is set and it could be read; otherwise <see langword="null"/>.</param>
public sealed record DuffCluster(int Index, IReadOnlyList<DuffFileEntry> Files, IReadOnlyList<byte>? Digest)
{
    /// <summary>Gets the size in bytes every file in the cluster shares.</summary>
    public long Size => Files[0].Size;
}
