using System.Security.Cryptography;

namespace Snip.Duff.Grouping;

[TestClass]
public sealed class DuffContentReaderTests
{
    private readonly List<DuffReadFailure> failures = [];

    [TestMethod]
    public void TryReadSample_FileLongerThanSample_ReadsFirst4096Bytes()
    {
        // dufffile.c get_file_sample: size = SAMPLE_SIZE, capped at the file's size.
        byte[] contents = Bytes(5000, 7);
        FakeDuffFileContents fake = new();
        fake.Add("a", contents);
        DuffCandidate candidate = Candidate("a", 5000);

        bool read = CreateReader(fake).TryReadSample(candidate);

        Assert.IsTrue(read);
        CollectionAssert.AreEqual(contents[..4096], candidate.Sample);
    }

    [TestMethod]
    public void TryReadSample_FileShorterThanSample_ReadsWholeFile()
    {
        FakeDuffFileContents fake = new();
        fake.Add("a", [1, 2, 3]);
        DuffCandidate candidate = Candidate("a", 3);

        bool read = CreateReader(fake).TryReadSample(candidate);

        Assert.IsTrue(read);
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, candidate.Sample);
    }

    [TestMethod]
    public void TryReadSample_AlreadySampled_DoesNotOpenAgain()
    {
        FakeDuffFileContents fake = new();
        fake.Add("a", [1, 2, 3]);
        DuffCandidate candidate = Candidate("a", 3);
        DuffContentReader reader = CreateReader(fake);
        reader.TryReadSample(candidate);

        bool read = reader.TryReadSample(candidate);

        Assert.IsTrue(read);
        Assert.AreEqual(1, fake.OpenCount("a"));
    }

    [TestMethod]
    public void TryReadSample_MissingFile_ReportsFailureAndMarksInvalid()
    {
        DuffCandidate candidate = Candidate("a", 3);

        bool read = CreateReader(new FakeDuffFileContents()).TryReadSample(candidate);

        Assert.IsFalse(read);
        Assert.IsTrue(candidate.IsInvalid);
        Assert.IsNull(candidate.Sample);
        Assert.HasCount(1, failures);
        Assert.AreEqual("a", failures[0].Path);
        Assert.IsInstanceOfType<FileNotFoundException>(failures[0].Error);
    }

    [TestMethod]
    public void TryReadSample_DeniedFile_ReportsFailure()
    {
        FakeDuffFileContents fake = new();
        fake.Add("a", [1]);
        fake.Deny("a");
        DuffCandidate candidate = Candidate("a", 1);

        bool read = CreateReader(fake).TryReadSample(candidate);

        Assert.IsFalse(read);
        Assert.IsInstanceOfType<UnauthorizedAccessException>(failures[0].Error);
    }

    [TestMethod]
    public void TryReadSample_FileShrankSinceMet_ReportsFailure()
    {
        // dufffile.c get_file_sample: a short fread marks the file INVALID.
        FakeDuffFileContents fake = new();
        fake.Add("a", [1, 2]);
        DuffCandidate candidate = Candidate("a", 3);

        bool read = CreateReader(fake).TryReadSample(candidate);

        Assert.IsFalse(read);
        Assert.IsTrue(candidate.IsInvalid);
        Assert.IsInstanceOfType<EndOfStreamException>(failures[0].Error);
    }

    [TestMethod]
    public void TryReadDigest_LargeFile_DigestsWholeFile()
    {
        byte[] contents = Bytes(20000, 3);
        FakeDuffFileContents fake = new();
        fake.Add("a", contents);
        DuffCandidate candidate = Candidate("a", 20000);

        bool read = CreateReader(fake).TryReadDigest(candidate);

        Assert.IsTrue(read);
        CollectionAssert.AreEqual(SHA1.HashData(contents), candidate.Digest);
    }

    [TestMethod]
    public void TryReadDigest_LargeFileAlreadySampled_DigestsWholeFile()
    {
        byte[] contents = Bytes(5000, 3);
        FakeDuffFileContents fake = new();
        fake.Add("a", contents);
        DuffCandidate candidate = Candidate("a", 5000);
        DuffContentReader reader = CreateReader(fake);
        reader.TryReadSample(candidate);

        bool read = reader.TryReadDigest(candidate);

        Assert.IsTrue(read);
        CollectionAssert.AreEqual(SHA1.HashData(contents), candidate.Digest);
        Assert.AreEqual(2, fake.OpenCount("a"));
    }

    [TestMethod]
    public void TryReadDigest_SampledSmallFile_DigestsSampleWithoutOpeningAgain()
    {
        // dufffile.c get_file_digest: a SAMPLED file no larger than SAMPLE_SIZE digests its sample.
        FakeDuffFileContents fake = new();
        fake.Add("a", [1, 2, 3]);
        DuffCandidate candidate = Candidate("a", 3);
        DuffContentReader reader = CreateReader(fake);
        reader.TryReadSample(candidate);

        bool read = reader.TryReadDigest(candidate);

        Assert.IsTrue(read);
        CollectionAssert.AreEqual(SHA1.HashData(new byte[] { 1, 2, 3 }), candidate.Digest);
        Assert.AreEqual(1, fake.OpenCount("a"));
    }

    [TestMethod]
    public void TryReadDigest_EmptyFile_DigestsNothingWithoutOpening()
    {
        FakeDuffFileContents fake = new();
        DuffCandidate candidate = Candidate("a", 0);

        bool read = CreateReader(fake).TryReadDigest(candidate);

        Assert.IsTrue(read);
        CollectionAssert.AreEqual(SHA1.HashData([]), candidate.Digest);
        Assert.AreEqual(0, fake.OpenCount("a"));
    }

    [TestMethod]
    public void TryReadDigest_AlreadyDigested_DoesNotOpenAgain()
    {
        FakeDuffFileContents fake = new();
        fake.Add("a", Bytes(5000, 1));
        DuffCandidate candidate = Candidate("a", 5000);
        DuffContentReader reader = CreateReader(fake);
        reader.TryReadDigest(candidate);

        bool read = reader.TryReadDigest(candidate);

        Assert.IsTrue(read);
        Assert.AreEqual(1, fake.OpenCount("a"));
    }

    [TestMethod]
    public void TryReadDigest_MissingFile_ReportsFailureAndMarksInvalid()
    {
        DuffCandidate candidate = Candidate("a", 5000);

        bool read = CreateReader(new FakeDuffFileContents()).TryReadDigest(candidate);

        Assert.IsFalse(read);
        Assert.IsTrue(candidate.IsInvalid);
        Assert.IsNull(candidate.Digest);
        Assert.HasCount(1, failures);
    }

    [TestMethod]
    public void TryReadDigest_DeniedFile_ReportsFailure()
    {
        FakeDuffFileContents fake = new();
        fake.Add("a", [1]);
        fake.Deny("a");
        DuffCandidate candidate = Candidate("a", 1);

        bool read = CreateReader(fake).TryReadDigest(candidate);

        Assert.IsFalse(read);
        Assert.IsInstanceOfType<UnauthorizedAccessException>(failures[0].Error);
    }

    [TestMethod]
    [DataRow(DuffDigestAlgorithm.Sha1, 20)]
    [DataRow(DuffDigestAlgorithm.Sha256, 32)]
    [DataRow(DuffDigestAlgorithm.Sha384, 48)]
    [DataRow(DuffDigestAlgorithm.Sha512, 64)]
    public void TryReadDigest_ChosenAlgorithm_DigestsWithIt(DuffDigestAlgorithm algorithm, int length)
    {
        byte[] contents = Bytes(100, 9);
        FakeDuffFileContents fake = new();
        fake.Add("a", contents);
        DuffCandidate candidate = Candidate("a", 100);

        new DuffContentReader(fake, algorithm, failures.Add).TryReadDigest(candidate);

        Assert.HasCount(length, candidate.Digest!);
        CollectionAssert.AreEqual(CryptographicOperations.HashData(DuffContentReader.ToHashAlgorithmName(algorithm), contents), candidate.Digest);
    }

    [TestMethod]
    public void ToHashAlgorithmName_UnknownAlgorithm_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => DuffContentReader.ToHashAlgorithmName((DuffDigestAlgorithm)99));
    }

    [TestMethod]
    public void CompareContents_IdenticalFiles_ReturnsTrue()
    {
        FakeDuffFileContents fake = new();
        fake.Add("a", Bytes(300, 1));
        fake.Add("b", Bytes(300, 1));

        bool equal = CreateReader(fake).CompareContents(Candidate("a", 300), Candidate("b", 300));

        Assert.IsTrue(equal);
    }

    [TestMethod]
    public void CompareContents_FilesDiffer_ReturnsFalse()
    {
        FakeDuffFileContents fake = new();
        fake.Add("a", [1, 2, 3]);
        fake.Add("b", [1, 9, 3]);

        bool equal = CreateReader(fake).CompareContents(Candidate("a", 3), Candidate("b", 3));

        Assert.IsFalse(equal);
        Assert.IsEmpty(failures);
    }

    [TestMethod]
    public void CompareContents_FirstFileShrank_ReturnsFalse()
    {
        // dufffile.c compare_file_contents: equal only when count == first->size.
        FakeDuffFileContents fake = new();
        fake.Add("a", [1, 2]);
        fake.Add("b", [1, 2]);

        bool equal = CreateReader(fake).CompareContents(Candidate("a", 3), Candidate("b", 3));

        Assert.IsFalse(equal);
    }

    [TestMethod]
    public void CompareContents_FirstMissing_MarksFirstInvalid()
    {
        FakeDuffFileContents fake = new();
        fake.Add("b", [1]);
        DuffCandidate first = Candidate("a", 1);
        DuffCandidate second = Candidate("b", 1);

        bool equal = CreateReader(fake).CompareContents(first, second);

        Assert.IsFalse(equal);
        Assert.IsTrue(first.IsInvalid);
        Assert.IsFalse(second.IsInvalid);
        Assert.AreEqual(0, fake.OpenCount("b"));
    }

    [TestMethod]
    public void CompareContents_SecondDenied_MarksSecondInvalid()
    {
        FakeDuffFileContents fake = new();
        fake.Add("a", [1]);
        fake.Add("b", [1]);
        fake.Deny("b");
        DuffCandidate first = Candidate("a", 1);
        DuffCandidate second = Candidate("b", 1);

        bool equal = CreateReader(fake).CompareContents(first, second);

        Assert.IsFalse(equal);
        Assert.IsFalse(first.IsInvalid);
        Assert.IsTrue(second.IsInvalid);
    }

    [TestMethod]
    public void CompareContents_ReadsFailMidway_MarksBothInvalidFirstFirst()
    {
        FakeDuffFileContents fake = new();
        fake.Add("a", [1, 2, 3]);
        fake.Add("b", [1, 2, 3]);
        fake.FailReadAt("a", 1);
        fake.FailReadAt("b", 1);
        DuffCandidate first = Candidate("a", 3);
        DuffCandidate second = Candidate("b", 3);

        bool equal = CreateReader(fake).CompareContents(first, second);

        Assert.IsFalse(equal);
        Assert.IsTrue(first.IsInvalid);
        Assert.IsTrue(second.IsInvalid);
        CollectionAssert.AreEqual(new[] { "a", "b" }, failures.Select(failure => failure.Path).ToArray());
    }

    internal static byte[] Bytes(int length, int seed)
    {
        byte[] bytes = new byte[length];
        for (int i = 0; i < length; i++)
        {
            bytes[i] = (byte)((i * 31) + seed);
        }

        return bytes;
    }

    private static DuffCandidate Candidate(string path, long size) => new(new DuffFileEntry(path, size, null));

    private DuffContentReader CreateReader(FakeDuffFileContents fake) => new(fake, DuffDigestAlgorithm.Sha1, failures.Add);
}
