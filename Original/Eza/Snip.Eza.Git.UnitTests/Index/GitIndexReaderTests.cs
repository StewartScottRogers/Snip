using System.Buffers.Binary;
using System.Text;

namespace Snip.Eza.Git.Index;

[TestClass]
public sealed class GitIndexReaderTests
{
    // Written by git 2.x: a.txt ("hello\n") and sub/b.txt ("abc") staged, committed, then
    // `git update-index --index-version 2`; the index ends with a TREE extension.
    private const string GitVersion2WithTree =
        "4449524300000002000000026b23d0d50ef5de186b23d0d50ef5de180000000000000000000081a4000000000000000000000006ce013625030ba8dba906f756967f9e9ca394464a0005612e74787400000000006b23d0d50f051ff46b23d0d50f051ff40000000000000000000081a4000000000000000000000003f2ba8f84ab5c1bce84a7b441cb1959cfc7093b7f00097375622f622e747874005452454500000035003220310a5764da4abf88ac69e6fb6eb0e2159683000876d1737562003120300a30197e306d6602b28c06d31a8540475ce2dd4a40f6bd259b027d17cb7f6d4acf2110a549a3a210ef";

    // Written by git: the same two files plus sub/c.txt added with `git add -N`, whose
    // intent-to-add bit makes an extended-flags entry, at `--index-version 3`.
    private const string GitVersion3WithExtendedEntry =
        "4449524300000003000000036b23d0d50ef5de186b23d0d50ef5de180000000000000000000081a4000000000000000000000006ce013625030ba8dba906f756967f9e9ca394464a0005612e74787400000000006b23d0d50f051ff46b23d0d50f051ff40000000000000000000081a4000000000000000000000003f2ba8f84ab5c1bce84a7b441cb1959cfc7093b7f00097375622f622e74787400000000000000000000000000000000000000000000000000000081a4000000000000000000000000e69de29bb2d1d6434b8b29ae775ad8c2e48c5391400920007375622f632e74787400000000000000d0abcfbbeae88cf5b6baaa2075eeaa58f9cd1a2e";

    // Written by git: the same index at `--index-version 4`, with prefix-compressed paths.
    private const string GitVersion4 =
        "4449524300000004000000036b23d0d50ef5de186b23d0d50ef5de180000000000000000000081a4000000000000000000000006ce013625030ba8dba906f756967f9e9ca394464a000500612e747874006b23d0d50f051ff46b23d0d50f051ff40000000000000000000081a4000000000000000000000003f2ba8f84ab5c1bce84a7b441cb1959cfc7093b7f0009057375622f622e74787400000000000000000000000000000000000000000000000000000081a4000000000000000000000000e69de29bb2d1d6434b8b29ae775ad8c2e48c53914009200005632e74787400d2975e3601ce4d0e76dc16af0c84d0d8304bc2ae";

    private static readonly GitIndexEntry FileA =
        new("a.txt", 0, 0x81A4, "ce013625030ba8dba906f756967f9e9ca394464a", 6, 1_797_509_333, 250_994_200);

    private static readonly GitIndexEntry FileB =
        new("sub/b.txt", 0, 0x81A4, "f2ba8f84ab5c1bce84a7b441cb1959cfc7093b7f", 3, 1_797_509_333, 251_994_100);

    private static readonly GitIndexEntry IntentToAddC =
        new("sub/c.txt", 0, 0x81A4, "e69de29bb2d1d6434b8b29ae775ad8c2e48c5391", 0, 0, 0);

    [TestMethod]
    public void Read_GitVersion2WithTreeExtension_ReadsEntriesAndSkipsExtension()
    {
        byte[] index = Convert.FromHexString(GitVersion2WithTree);

        IReadOnlyList<GitIndexEntry> entries = GitIndexReader.Read(index);

        CollectionAssert.AreEqual(new[] { FileA, FileB }, entries.ToArray());
    }

    [TestMethod]
    public void Read_GitVersion3WithExtendedFlagsEntry_ReadsEveryEntry()
    {
        byte[] index = Convert.FromHexString(GitVersion3WithExtendedEntry);

        IReadOnlyList<GitIndexEntry> entries = GitIndexReader.Read(index);

        CollectionAssert.AreEqual(new[] { FileA, FileB, IntentToAddC }, entries.ToArray());
    }

    [TestMethod]
    public void Read_GitVersion4PrefixCompressedPaths_ReadsTheSameEntriesAsVersion3()
    {
        byte[] index = Convert.FromHexString(GitVersion4);

        IReadOnlyList<GitIndexEntry> entries = GitIndexReader.Read(index);

        CollectionAssert.AreEqual(new[] { FileA, FileB, IntentToAddC }, entries.ToArray());
    }

    [TestMethod]
    public void Read_ConflictStages_ReadsEachStage()
    {
        byte[] index =
        [
            .. GitIndexBytes.Header(2, 3),
            .. GitIndexBytes.PaddedEntry("both.txt", stage: 1),
            .. GitIndexBytes.PaddedEntry("both.txt", stage: 2),
            .. GitIndexBytes.PaddedEntry("both.txt", stage: 3), .. GitIndexBytes.NoChecksum,
        ];

        IReadOnlyList<GitIndexEntry> entries = GitIndexReader.Read(index);

        CollectionAssert.AreEqual(
            new[] { GitIndexBytes.Expected("both.txt", 1), GitIndexBytes.Expected("both.txt", 2), GitIndexBytes.Expected("both.txt", 3) },
            entries.ToArray());
    }

    [TestMethod]
    public void Read_PathFillingTheEntryToAMultipleOfEight_PadsWithAFullEightNuls()
    {
        // 62 header bytes + 2 path bytes = 64, so the NUL padding is a whole 8 bytes.
        byte[] index = [.. GitIndexBytes.Header(2, 2), .. GitIndexBytes.PaddedEntry("ab"), .. GitIndexBytes.PaddedEntry("c"), .. GitIndexBytes.NoChecksum];

        IReadOnlyList<GitIndexEntry> entries = GitIndexReader.Read(index);

        CollectionAssert.AreEqual(new[] { GitIndexBytes.Expected("ab"), GitIndexBytes.Expected("c") }, entries.ToArray());
    }

    [TestMethod]
    public void Read_Version4StripCountOfTwoVarintBytes_StripsThatManyBytes()
    {
        string longPath = new('a', 130);
        byte[] index =
        [
            .. GitIndexBytes.Header(4, 2),
            .. GitIndexBytes.CompressedEntry([0x00], longPath),
            .. GitIndexBytes.CompressedEntry([0x80, 0x00], "b"), .. GitIndexBytes.NoChecksum,
        ];

        IReadOnlyList<GitIndexEntry> entries = GitIndexReader.Read(index);

        Assert.AreEqual("aab", entries[1].Path);
    }

    [TestMethod]
    public void Read_NoEntries_ReadsEmpty()
    {
        byte[] index = [.. GitIndexBytes.Header(2, 0), .. GitIndexBytes.NoChecksum];

        IReadOnlyList<GitIndexEntry> entries = GitIndexReader.Read(index);

        Assert.IsEmpty(entries);
    }

    [TestMethod]
    public void Read_ShorterThanTheHeader_Throws()
    {
        byte[] index = [.. "DIRC"u8, 0, 0, 0, 2];

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    public void Read_WrongSignature_Throws()
    {
        byte[] index = [.. GitIndexBytes.Header(2, 0), .. GitIndexBytes.NoChecksum];
        index[0] = (byte)'X';

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    [DataRow(1u)]
    [DataRow(5u)]
    public void Read_UnsupportedVersion_Throws(uint version)
    {
        byte[] index = [.. GitIndexBytes.Header(version, 0), .. GitIndexBytes.NoChecksum];

        InvalidDataException exception = Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));

        Assert.Contains($"version {version}", exception.Message);
    }

    [TestMethod]
    public void Read_EntryHeaderCutShort_Throws()
    {
        byte[] index = [.. GitIndexBytes.Header(2, 1), .. new byte[61]];

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    public void Read_ExtendedFlagsWordCutShort_Throws()
    {
        byte[] index = [.. GitIndexBytes.Header(3, 1), .. GitIndexBytes.EntryHeader(0, 1, extended: true)];

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    public void Read_PathWithoutNul_Throws()
    {
        byte[] index = [.. GitIndexBytes.Header(2, 1), .. GitIndexBytes.EntryHeader(0, 1, extended: false), (byte)'a'];

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    public void Read_Version4StripCountCutShort_Throws()
    {
        byte[] index = [.. GitIndexBytes.Header(4, 1), .. GitIndexBytes.EntryHeader(0, 1, extended: false), 0x80];

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    public void Read_Version4StripBeyondThePreviousPath_Throws()
    {
        byte[] index = [.. GitIndexBytes.Header(4, 1), .. GitIndexBytes.CompressedEntry([0x01], "a"), .. GitIndexBytes.NoChecksum];

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    public void Read_Version4ExtendedEntry_SkipsTheExtendedFlagsWord()
    {
        byte[] index = [.. GitIndexBytes.Header(4, 1), .. GitIndexBytes.CompressedEntry([0x00], "x", extended: true), .. GitIndexBytes.NoChecksum];

        IReadOnlyList<GitIndexEntry> entries = GitIndexReader.Read(index);

        Assert.AreEqual("x", entries[0].Path);
    }

    [TestMethod]
    public void ReadFromGitDirectory_NoIndexFile_ReadsEmpty()
    {
        string gitDirectory = Directory.CreateTempSubdirectory("snip-eza-git-").FullName;
        try
        {
            IReadOnlyList<GitIndexEntry> entries = GitIndexReader.ReadFromGitDirectory(gitDirectory);

            Assert.IsEmpty(entries);
        }
        finally
        {
            Directory.Delete(gitDirectory, recursive: true);
        }
    }

    [TestMethod]
    public void ReadFromGitDirectory_IndexFile_ReadsItsEntries()
    {
        string gitDirectory = Directory.CreateTempSubdirectory("snip-eza-git-").FullName;
        try
        {
            File.WriteAllBytes(Path.Combine(gitDirectory, "index"), Convert.FromHexString(GitVersion2WithTree));

            IReadOnlyList<GitIndexEntry> entries = GitIndexReader.ReadFromGitDirectory(gitDirectory);

            CollectionAssert.AreEqual(new[] { FileA, FileB }, entries.ToArray());
        }
        finally
        {
            Directory.Delete(gitDirectory, recursive: true);
        }
    }

    [TestMethod]
    public void Read_WrongChecksum_Throws()
    {
        byte[] index = Convert.FromHexString(GitVersion2WithTree);
        index[^1]++;

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    public void Read_EntriesReachingIntoTheChecksum_Throws()
    {
        byte[] index = [.. GitIndexBytes.Header(2, 1), .. GitIndexBytes.PaddedEntry("a"), .. new byte[19]];

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    [DataRow("link", 0u)]
    [DataRow("\x5bIN", 0u)]
    [DataRow("TREE", 9u)]
    [DataRow("TREE", uint.MaxValue)]
    public void Read_ExtensionThatMustBeUnderstoodOrIsCutShort_Throws(string name, uint length)
    {
        byte[] size = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(size, length);
        byte[] index = [.. GitIndexBytes.Header(2, 0), .. Encoding.ASCII.GetBytes(name.PadRight(4)), .. size, .. new byte[8], .. GitIndexBytes.NoChecksum];

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    public void Read_HugeCount_ThrowsAtTheFirstMissingEntry()
    {
        byte[] index = [.. GitIndexBytes.Header(2, uint.MaxValue), .. GitIndexBytes.PaddedEntry("a"), .. GitIndexBytes.NoChecksum];

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    [DataRow("../a")]
    [DataRow("a/./b")]
    [DataRow("/a")]
    [DataRow("a//b")]
    [DataRow("a/.GIT/config")]
    public void Read_PathOutOfTheWorkingTreeOrInAGitFolder_Throws(string path)
    {
        byte[] index = [.. GitIndexBytes.Header(2, 1), .. GitIndexBytes.PaddedEntry(path), .. GitIndexBytes.NoChecksum];

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
    }

    [TestMethod]
    public void Read_PathDeeperOrLongerThanAnyOnDisk_Throws()
    {
        foreach (string path in new[] { string.Concat(Enumerable.Repeat("a/", 300)) + "a", new string('a', 5000) })
        {
            byte[] index = [.. GitIndexBytes.Header(2, 1), .. GitIndexBytes.PaddedEntry(path), .. GitIndexBytes.NoChecksum];

            Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index));
        }
    }

    [TestMethod]
    public void Read_AssumeUnchangedAndSkipWorkTree_AreTakenAsUnchanged()
    {
        byte[] assumed = GitIndexBytes.PaddedEntry("a");
        assumed[60] |= 0x80;
        byte[] skipped = GitIndexBytes.PaddedEntry("b", extended: true);
        skipped[62] |= 0x40;
        byte[] index = [.. GitIndexBytes.Header(3, 3), .. assumed, .. skipped, .. GitIndexBytes.PaddedEntry("c", extended: true), .. GitIndexBytes.NoChecksum];

        IReadOnlyList<GitIndexEntry> entries = GitIndexReader.Read(index);

        CollectionAssert.AreEqual(new[] { true, true, false }, entries.Select(entry => entry.IsTakenAsUnchanged).ToArray());
    }

    [TestMethod]
    public void Read_PathsLongerInAllThanTheBound_Throws()
    {
        byte[] index =
        [
            .. GitIndexBytes.Header(4, 2),
            .. GitIndexBytes.CompressedEntry([0x00], "abcdef"),
            .. GitIndexBytes.CompressedEntry([0x00], "g"),
            .. GitIndexBytes.NoChecksum,
        ];

        Assert.HasCount(2, GitIndexReader.Read(index, maximumTotalPathLength: 13));
        Assert.ThrowsExactly<InvalidDataException>(() => GitIndexReader.Read(index, maximumTotalPathLength: 12));
    }
}
