using System.Security.Cryptography;

namespace Snip.Duff.Grouping;

[TestClass]
public sealed class DuffCandidateGrouperTests
{
    private readonly FakeDuffFileContents fake = new();
    private readonly List<DuffReadFailure> failures = [];

    [TestMethod]
    public void Constructor_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new DuffCandidateGrouper(null!, fake, failures.Add));
        Assert.ThrowsExactly<ArgumentNullException>(() => new DuffCandidateGrouper(new DuffGroupingOptions(), null!, failures.Add));
        Assert.ThrowsExactly<ArgumentNullException>(() => new DuffCandidateGrouper(new DuffGroupingOptions(), fake, null!));
    }

    [TestMethod]
    public void GroupClusters_NullEntries_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CreateGrouper(new DuffGroupingOptions()).GroupClusters(null!));
    }

    [TestMethod]
    public void GroupClusters_NoDuplicates_YieldsNothing()
    {
        DuffFileEntry[] entries = [File("a", [1, 2, 3]), File("b", [1, 2, 4]), File("c", [1, 2])];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions(), entries);

        Assert.IsEmpty(clusters);
    }

    [TestMethod]
    public void GroupClusters_SizesInOneBucket_OnlySameSizeFilesCluster()
    {
        // duffdriver.c BUCKET_INDEX: sizes 3 and 1027 share bucket 3; compare_files rejects different sizes.
        DuffFileEntry[] entries = [File("a", new byte[3]), File("b", new byte[1027]), File("c", new byte[3])];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions(), entries);

        Assert.HasCount(1, clusters);
        CollectionAssert.AreEqual(new[] { "a", "c" }, Paths(clusters[0]));
        Assert.AreEqual(3, clusters[0].Size);
    }

    [TestMethod]
    public void GroupClusters_SeveralBuckets_ClustersComeInBucketOrder()
    {
        // duffdriver.c process_clusters: for (i = 0; i < BUCKET_COUNT; i++), bucket = size & 1023.
        DuffFileEntry[] entries =
        [
            File("two-a", new byte[2]), File("two-b", new byte[2]),
            File("big-a", new byte[1025]), File("big-b", new byte[1025]),
            File("kib-a", new byte[1024]), File("kib-b", new byte[1024]),
        ];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions(), entries);

        CollectionAssert.AreEqual(new[] { "kib-a", "big-a", "two-a" }, clusters.Select(cluster => cluster.Files[0].Path).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, clusters.Select(cluster => cluster.Index).ToArray());
    }

    [TestMethod]
    public void GroupClusters_InterleavedDuplicates_KeepFirstMetOrder()
    {
        // duffdriver.c process_clusters: the cluster starts at the first unreported file and
        // collects later files (second = first + 1 ...) in the order they were met.
        DuffFileEntry[] entries = [File("a", [1, 1]), File("b", [2, 2]), File("c", [1, 1]), File("d", [2, 2]), File("e", [1, 1])];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions(), entries);

        Assert.HasCount(2, clusters);
        CollectionAssert.AreEqual(new[] { "a", "c", "e" }, Paths(clusters[0]));
        CollectionAssert.AreEqual(new[] { "b", "d" }, Paths(clusters[1]));
    }

    [TestMethod]
    public void GroupClusters_EmptyFiles_ClusterTogether()
    {
        DuffFileEntry[] entries = [File("a", []), File("b", [])];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions(), entries);

        CollectionAssert.AreEqual(new[] { "a", "b" }, Paths(clusters[0]));
    }

    [TestMethod]
    public void GroupClusters_IgnoreEmpty_NeverReportsEmptyFiles()
    {
        // duffdriver.c process_file: with -z an empty file is never added to a bucket.
        DuffFileEntry[] entries = [File("a", []), File("b", []), File("c", [5]), File("d", [5])];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions { IgnoreEmpty = true }, entries);

        Assert.HasCount(1, clusters);
        CollectionAssert.AreEqual(new[] { "c", "d" }, Paths(clusters[0]));
    }

    [TestMethod]
    public void GroupClusters_HardLinksWithoutPhysical_AllReported()
    {
        DuffFileIdentity identity = new(1, 7);
        DuffFileEntry[] entries = [File("a", [1], identity), File("b", [1], identity), File("c", [1], new DuffFileIdentity(1, 8))];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions(), entries);

        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, Paths(clusters[0]));
    }

    [TestMethod]
    public void GroupClusters_HardLinksInPhysicalMode_CountOnce()
    {
        // duffdriver.c process_file: with -p an entry whose device and inode is already in its bucket is dropped.
        DuffFileIdentity identity = new(1, 7);
        DuffFileEntry[] entries = [File("a", [1], identity), File("b", [1], identity), File("c", [1], new DuffFileIdentity(1, 8)), File("d", [1])];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions { Physical = true }, entries);

        CollectionAssert.AreEqual(new[] { "a", "c", "d" }, Paths(clusters[0]));
    }

    [TestMethod]
    public void GroupClusters_InvalidFirstFile_StopsItsComparisons()
    {
        // duffdriver.c process_clusters: when compare_files fails and first is INVALID, break.
        fake.Add("b", [1]);
        fake.Add("c", [1]);
        DuffFileEntry[] entries = [new DuffFileEntry("a", 1, null), new DuffFileEntry("b", 1, null), new DuffFileEntry("c", 1, null)];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions(), entries);

        CollectionAssert.AreEqual(new[] { "b", "c" }, Paths(clusters[0]));
        Assert.HasCount(1, failures);
        Assert.AreEqual("a", failures[0].Path);
    }

    [TestMethod]
    public void GroupClusters_InvalidSecondFile_IsSkippedAfterwards()
    {
        fake.Add("a", [1]);
        fake.Add("c", [1]);
        DuffFileEntry[] entries = [new DuffFileEntry("a", 1, null), new DuffFileEntry("b", 1, null), new DuffFileEntry("c", 1, null)];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions(), entries);

        Assert.HasCount(1, clusters);
        CollectionAssert.AreEqual(new[] { "a", "c" }, Paths(clusters[0]));
        Assert.AreEqual(1, fake.OpenCount("b"));
    }

    [TestMethod]
    public void GroupClusters_WithoutIncludeDigest_CarriesNoDigest()
    {
        DuffFileEntry[] entries = [File("a", [1, 2]), File("b", [1, 2])];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions(), entries);

        Assert.IsNull(clusters[0].Digest);
    }

    [TestMethod]
    public void GroupClusters_IncludeDigest_CarriesSha1ByDefault()
    {
        DuffFileEntry[] entries = [File("a", [1, 2]), File("b", [1, 2])];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions { IncludeDigest = true }, entries);

        CollectionAssert.AreEqual(SHA1.HashData(new byte[] { 1, 2 }), clusters[0].Digest!.ToArray());
    }

    [TestMethod]
    public void GroupClusters_IncludeDigestWithSha512_CarriesSha512()
    {
        DuffFileEntry[] entries = [File("a", [1, 2]), File("b", [1, 2])];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions { IncludeDigest = true, DigestAlgorithm = DuffDigestAlgorithm.Sha512 }, entries);

        CollectionAssert.AreEqual(SHA512.HashData(new byte[] { 1, 2 }), clusters[0].Digest!.ToArray());
    }

    [TestMethod]
    public void GroupClusters_IncludeDigestOfUnreadableFile_CarriesNoDigest()
    {
        // Hard links cluster without a read; the digest read then fails.
        DuffFileIdentity identity = new(1, 7);
        DuffFileEntry[] entries = [new DuffFileEntry("a", 1, identity), new DuffFileEntry("b", 1, identity)];

        List<DuffCluster> clusters = Group(new DuffGroupingOptions { IncludeDigest = true }, entries);

        Assert.IsNull(clusters[0].Digest);
        Assert.HasCount(1, failures);
    }

    private static string[] Paths(DuffCluster cluster) => [.. cluster.Files.Select(file => file.Path)];

    private DuffFileEntry File(string path, byte[] contents, DuffFileIdentity? identity = null)
    {
        fake.Add(path, contents);
        return new DuffFileEntry(path, contents.Length, identity);
    }

    private DuffCandidateGrouper CreateGrouper(DuffGroupingOptions options) => new(options, fake, failures.Add);

    private List<DuffCluster> Group(DuffGroupingOptions options, IEnumerable<DuffFileEntry> entries) => [.. CreateGrouper(options).GroupClusters(entries)];
}
