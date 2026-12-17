// Altered C# port of duff 0.5.2 src/duffdriver.c process_file and process_clusters
// (Copyright (c) 2005 Camilla Berglund, zlib/libpng licence); not the original software.
namespace Snip.Duff.Grouping;

/// <summary>Groups file entries into duff's clusters of files with identical contents, in duff's order.</summary>
public sealed class DuffCandidateGrouper
{
    /// <summary>The number of size buckets (<c>1 &lt;&lt; HASH_BITS</c>, duff.h's <c>HASH_BITS</c> is 10).</summary>
    internal const int BucketCount = 1 << 10;

    private readonly DuffGroupingOptions options;
    private readonly DuffContentReader reader;
    private readonly DuffFileComparer comparer;

    /// <summary>Initializes a new instance of the <see cref="DuffCandidateGrouper"/> class.</summary>
    /// <param name="options">The grouping options.</param>
    /// <param name="contents">The seam file contents are read through.</param>
    /// <param name="reportFailure">Receives each file whose read fails, when it fails; duff warns about it unless <c>-q</c> is given.</param>
    public DuffCandidateGrouper(DuffGroupingOptions options, IDuffFileContents contents, Action<DuffReadFailure> reportFailure)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(contents);
        ArgumentNullException.ThrowIfNull(reportFailure);
        this.options = options;
        reader = new DuffContentReader(contents, options.DigestAlgorithm, reportFailure);
        comparer = new DuffFileComparer(options, reader);
    }

    /// <summary>Takes every entry, then yields the clusters as duff reports them: bucket by bucket (size modulo 1024), and within a bucket by the first file's position.</summary>
    /// <param name="entries">The regular files, in the order duff met them.</param>
    /// <returns>The clusters, numbered from 1; files are compared as the clusters are enumerated.</returns>
    public IEnumerable<DuffCluster> GroupClusters(IEnumerable<DuffFileEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        return EnumerateClusters(FillBuckets(entries));
    }

    // duffdriver.c process_file: -z drops empty files; -p drops an entry whose device and
    // inode an entry already in its bucket has.
    private List<DuffCandidate>[] FillBuckets(IEnumerable<DuffFileEntry> entries)
    {
        List<DuffCandidate>[] buckets = new List<DuffCandidate>[BucketCount];
        for (int i = 0; i < BucketCount; i++)
        {
            buckets[i] = [];
        }

        foreach (DuffFileEntry entry in entries)
        {
            DuffCandidate candidate = new(entry);
            List<DuffCandidate> bucket = buckets[(int)(entry.Size & (BucketCount - 1))];
            if (IsAdmitted(candidate, bucket))
            {
                bucket.Add(candidate);
            }
        }

        return buckets;
    }

    private bool IsAdmitted(DuffCandidate candidate, List<DuffCandidate> bucket)
    {
        if (candidate.Entry.Size == 0 && options.IgnoreEmpty)
        {
            return false;
        }

        return !options.Physical || !bucket.Exists(other => DuffFileComparer.ShareIdentity(other, candidate));
    }

    // duffdriver.c process_clusters: each file not yet reported or invalid starts a cluster
    // of every later file in its bucket that compares equal to it.
    private IEnumerable<DuffCluster> EnumerateClusters(List<DuffCandidate>[] buckets)
    {
        int index = 1;
        foreach (List<DuffCandidate> bucket in buckets)
        {
            for (int first = 0; first < bucket.Count; first++)
            {
                List<DuffCandidate> duplicates = CollectDuplicates(bucket, first);
                if (duplicates.Count > 0)
                {
                    yield return CreateCluster(duplicates, index);
                    index++;
                }
            }
        }
    }

    private List<DuffCandidate> CollectDuplicates(List<DuffCandidate> bucket, int firstIndex)
    {
        List<DuffCandidate> duplicates = [];
        DuffCandidate first = bucket[firstIndex];
        if (!IsOpen(first))
        {
            return duplicates;
        }

        // A failed read of the first file ends its comparisons (the break after a mismatch).
        for (int second = firstIndex + 1; second < bucket.Count && !first.IsInvalid; second++)
        {
            DuffCandidate candidate = bucket[second];
            if (!IsOpen(candidate))
            {
                continue;
            }

            if (comparer.AreDuplicates(first, candidate))
            {
                AddToCluster(duplicates, first, candidate);
            }
        }

        return duplicates;
    }

    private static bool IsOpen(DuffCandidate candidate) => !candidate.IsInvalid && !candidate.IsReported;

    private static void AddToCluster(List<DuffCandidate> duplicates, DuffCandidate first, DuffCandidate second)
    {
        if (duplicates.Count == 0)
        {
            duplicates.Add(first);
            first.IsReported = true;
        }

        duplicates.Add(second);
        second.IsReported = true;
    }

    private DuffCluster CreateCluster(List<DuffCandidate> duplicates, int index)
    {
        DuffCandidate first = duplicates[0];
        IReadOnlyList<byte>? digest = options.IncludeDigest && reader.TryReadDigest(first) ? first.Digest : null;
        return new DuffCluster(index, [.. duplicates.Select(candidate => candidate.Entry)], digest);
    }
}
