namespace Snip.Duff.Grouping;

[TestClass]
public sealed class DuffFileComparerTests
{
    private static readonly DuffFileIdentity SharedIdentity = new(1, 42);

    private readonly FakeDuffFileContents fake = new();
    private readonly List<DuffReadFailure> failures = [];

    [TestMethod]
    public void AreDuplicates_DifferentSizes_ReturnsFalseWithoutReading()
    {
        bool equal = Compare(new DuffGroupingOptions(), Candidate("a", 1), Candidate("b", 2));

        Assert.IsFalse(equal);
        Assert.AreEqual(0, fake.OpenCount("a"));
    }

    [TestMethod]
    public void AreDuplicates_BothEmpty_ReturnsTrueWithoutReading()
    {
        bool equal = Compare(new DuffGroupingOptions(), Candidate("a", 0), Candidate("b", 0));

        Assert.IsTrue(equal);
        Assert.AreEqual(0, fake.OpenCount("a"));
    }

    [TestMethod]
    public void AreDuplicates_SameDeviceAndInode_ReturnsTrueWithoutReading()
    {
        // dufffile.c compare_files: without -p, one device and inode is one file.
        bool equal = Compare(new DuffGroupingOptions(), Candidate("a", 10, SharedIdentity), Candidate("b", 10, SharedIdentity));

        Assert.IsTrue(equal);
        Assert.AreEqual(0, fake.OpenCount("a"));
    }

    [TestMethod]
    public void AreDuplicates_SameDeviceAndInodeInPhysicalMode_ComparesContents()
    {
        fake.Add("a", [1, 2]);
        fake.Add("b", [1, 3]);

        bool equal = Compare(new DuffGroupingOptions { Physical = true }, Candidate("a", 2, SharedIdentity), Candidate("b", 2, SharedIdentity));

        Assert.IsFalse(equal);
        Assert.AreEqual(1, fake.OpenCount("a"));
    }

    [TestMethod]
    public void AreDuplicates_UnknownIdentities_ComparesContents()
    {
        fake.Add("a", [1, 2]);
        fake.Add("b", [1, 3]);

        bool equal = Compare(new DuffGroupingOptions(), Candidate("a", 2), Candidate("b", 2));

        Assert.IsFalse(equal);
    }

    [TestMethod]
    public void AreDuplicates_SmallEqualFiles_MatchOnSampleWithoutDigest()
    {
        // dufffile.c compare_files: a file no larger than SAMPLE_SIZE is settled by its sample.
        fake.Add("a", DuffContentReaderTests.Bytes(4096, 1));
        fake.Add("b", DuffContentReaderTests.Bytes(4096, 1));
        DuffCandidate first = Candidate("a", 4096);

        bool equal = Compare(new DuffGroupingOptions(), first, Candidate("b", 4096));

        Assert.IsTrue(equal);
        Assert.IsNull(first.Digest);
    }

    [TestMethod]
    public void AreDuplicates_LargeFilesDifferingInSample_ReadOnlyTheSample()
    {
        byte[] second = DuffContentReaderTests.Bytes(5000, 1);
        second[10] ^= 0xFF;
        fake.Add("a", DuffContentReaderTests.Bytes(5000, 1));
        fake.Add("b", second);
        DuffCandidate first = Candidate("a", 5000);

        bool equal = Compare(new DuffGroupingOptions(), first, Candidate("b", 5000));

        Assert.IsFalse(equal);
        Assert.IsNull(first.Digest);
        Assert.AreEqual(1, fake.OpenCount("a"));
    }

    [TestMethod]
    public void AreDuplicates_LargeFilesDifferingAfterSample_ComparesDigests()
    {
        byte[] second = DuffContentReaderTests.Bytes(5000, 1);
        second[4500] ^= 0xFF;
        fake.Add("a", DuffContentReaderTests.Bytes(5000, 1));
        fake.Add("b", second);
        DuffCandidate first = Candidate("a", 5000);

        bool equal = Compare(new DuffGroupingOptions(), first, Candidate("b", 5000));

        Assert.IsFalse(equal);
        Assert.IsNotNull(first.Sample);
        Assert.IsNotNull(first.Digest);
    }

    [TestMethod]
    public void AreDuplicates_LargeEqualFiles_ReturnsTrue()
    {
        fake.Add("a", DuffContentReaderTests.Bytes(5000, 1));
        fake.Add("b", DuffContentReaderTests.Bytes(5000, 1));

        bool equal = Compare(new DuffGroupingOptions(), Candidate("a", 5000), Candidate("b", 5000));

        Assert.IsTrue(equal);
    }

    [TestMethod]
    public void AreDuplicates_BelowSampleLimit_SkipsTheSample()
    {
        // dufffile.c compare_files: only first->size >= sample_limit is sampled.
        fake.Add("a", [1, 2, 3]);
        fake.Add("b", [1, 2, 3]);
        DuffCandidate first = Candidate("a", 3);

        bool equal = Compare(new DuffGroupingOptions { SampleLimit = 4 }, first, Candidate("b", 3));

        Assert.IsTrue(equal);
        Assert.IsNull(first.Sample);
        Assert.IsNotNull(first.Digest);
    }

    [TestMethod]
    public void AreDuplicates_AtSampleLimit_SamplesFirst()
    {
        fake.Add("a", [1, 2, 3]);
        fake.Add("b", [1, 2, 3]);
        DuffCandidate first = Candidate("a", 3);

        bool equal = Compare(new DuffGroupingOptions { SampleLimit = 3 }, first, Candidate("b", 3));

        Assert.IsTrue(equal);
        Assert.IsNotNull(first.Sample);
        Assert.IsNull(first.Digest);
    }

    [TestMethod]
    public void AreDuplicates_Thorough_ComparesBytesInsteadOfDigests()
    {
        fake.Add("a", DuffContentReaderTests.Bytes(5000, 1));
        fake.Add("b", DuffContentReaderTests.Bytes(5000, 1));
        DuffCandidate first = Candidate("a", 5000);

        bool equal = Compare(new DuffGroupingOptions { Thorough = true }, first, Candidate("b", 5000));

        Assert.IsTrue(equal);
        Assert.IsNull(first.Digest);
        Assert.AreEqual(2, fake.OpenCount("a"));
    }

    [TestMethod]
    public void AreDuplicates_FirstSampleFails_ReturnsFalseWithoutReadingSecond()
    {
        fake.Add("b", [1]);

        bool equal = Compare(new DuffGroupingOptions(), Candidate("a", 1), Candidate("b", 1));

        Assert.IsFalse(equal);
        Assert.AreEqual(0, fake.OpenCount("b"));
    }

    [TestMethod]
    public void AreDuplicates_SecondSampleFails_ReturnsFalse()
    {
        fake.Add("a", [1]);

        bool equal = Compare(new DuffGroupingOptions(), Candidate("a", 1), Candidate("b", 1));

        Assert.IsFalse(equal);
        Assert.HasCount(1, failures);
    }

    [TestMethod]
    public void AreDuplicates_FirstDigestFails_ReturnsFalseWithoutReadingSecond()
    {
        fake.Add("b", [1]);

        bool equal = Compare(new DuffGroupingOptions { SampleLimit = 10 }, Candidate("a", 1), Candidate("b", 1));

        Assert.IsFalse(equal);
        Assert.AreEqual(0, fake.OpenCount("b"));
    }

    [TestMethod]
    public void AreDuplicates_SecondDigestFails_ReturnsFalse()
    {
        fake.Add("a", [1]);
        DuffCandidate second = Candidate("b", 1);

        bool equal = Compare(new DuffGroupingOptions { SampleLimit = 10 }, Candidate("a", 1), second);

        Assert.IsFalse(equal);
        Assert.IsTrue(second.IsInvalid);
    }

    [TestMethod]
    public void ShareIdentity_FirstUnknown_ReturnsFalse()
    {
        bool shared = DuffFileComparer.ShareIdentity(Candidate("a", 1), Candidate("b", 1, SharedIdentity));

        Assert.IsFalse(shared);
    }

    [TestMethod]
    public void ShareIdentity_SecondUnknown_ReturnsFalse()
    {
        bool shared = DuffFileComparer.ShareIdentity(Candidate("a", 1, SharedIdentity), Candidate("b", 1));

        Assert.IsFalse(shared);
    }

    [TestMethod]
    public void ShareIdentity_DifferentInodes_ReturnsFalse()
    {
        bool shared = DuffFileComparer.ShareIdentity(Candidate("a", 1, SharedIdentity), Candidate("b", 1, new DuffFileIdentity(1, 43)));

        Assert.IsFalse(shared);
    }

    private static DuffCandidate Candidate(string path, long size, DuffFileIdentity? identity = null) => new(new DuffFileEntry(path, size, identity));

    private bool Compare(DuffGroupingOptions options, DuffCandidate first, DuffCandidate second) =>
        new DuffFileComparer(options, new DuffContentReader(fake, options.DigestAlgorithm, failures.Add)).AreDuplicates(first, second);
}
