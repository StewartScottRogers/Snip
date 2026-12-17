// Altered C# port of duff 0.5.2 src/dufffile.c compare_files (Copyright (c) 2005 Camilla
// Berglund, zlib/libpng licence); not the original software.
namespace Snip.Duff.Grouping;

/// <summary>Decides whether two files have identical contents, as duff's <c>compare_files</c> does.</summary>
/// <param name="options">The grouping options.</param>
/// <param name="reader">Reads the files' samples, digests and bytes.</param>
internal sealed class DuffFileComparer(DuffGroupingOptions options, DuffContentReader reader)
{
    /// <summary>Compares two files: by size, then device and inode, then a sample, then a digest or the bytes.</summary>
    /// <param name="first">The file met first.</param>
    /// <param name="second">The file met later.</param>
    /// <returns><see langword="true"/> when duff counts the files as duplicates.</returns>
    public bool AreDuplicates(DuffCandidate first, DuffCandidate second)
    {
        long size = first.Entry.Size;
        if (size != second.Entry.Size)
        {
            return false;
        }

        if (size == 0 || (!options.Physical && ShareIdentity(first, second)))
        {
            return true;
        }

        return CompareContents(first, second, size);
    }

    /// <summary>Tells whether two entries are known to be the same file: the same device and inode.</summary>
    /// <param name="first">The first entry.</param>
    /// <param name="second">The second entry.</param>
    /// <returns><see langword="true"/> when both identities are known and equal.</returns>
    internal static bool ShareIdentity(DuffCandidate first, DuffCandidate second) =>
        first.Entry.Identity is { } firstIdentity && second.Entry.Identity is { } secondIdentity && firstIdentity == secondIdentity;

    // A file of at least the sample limit is compared on its sample first; a file no larger
    // than the sample is then settled.
    private bool CompareContents(DuffCandidate first, DuffCandidate second, long size)
    {
        if (size < options.SampleLimit)
        {
            return CompareWholeFiles(first, second);
        }

        return SamplesMatch(first, second) && (size <= DuffContentReader.SampleSize || CompareWholeFiles(first, second));
    }

    private bool CompareWholeFiles(DuffCandidate first, DuffCandidate second) =>
        options.Thorough ? reader.CompareContents(first, second) : DigestsMatch(first, second);

    private bool SamplesMatch(DuffCandidate first, DuffCandidate second) =>
        reader.TryReadSample(first) && reader.TryReadSample(second) && first.Sample.AsSpan().SequenceEqual(second.Sample);

    private bool DigestsMatch(DuffCandidate first, DuffCandidate second) =>
        reader.TryReadDigest(first) && reader.TryReadDigest(second) && first.Digest.AsSpan().SequenceEqual(second.Digest);
}
