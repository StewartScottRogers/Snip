using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Pins GitIndex's reading of index versions 2, 3 and 4.</summary>
[TestClass]
public sealed class GitIndexTests
{
    private static readonly string IdA = new('a', 40);
    private static readonly string IdB = new('b', 40);
    private static readonly string IdC = new('c', 40);

    [TestMethod]
    [DataRow(2u)]
    [DataRow(3u)]
    [DataRow(4u)]
    public void ReadEntries_EachVersion_ReadsStageZeroPaths(uint version)
    {
        byte[] index = GitFixture.Index(version, ("dir/one.txt", IdA, 0), ("dir/two.txt", IdB, 0), ("long-name-of-eight.txt", IdC, 2));

        IReadOnlyDictionary<string, string> entries = GitIndex.ReadEntries(index);

        Assert.AreEqual("dir/one.txt=" + IdA + ";dir/two.txt=" + IdB, string.Join(";", entries.OrderBy(e => e.Key, StringComparer.Ordinal).Select(e => $"{e.Key}={e.Value}")));
    }

    [TestMethod]
    public void ReadEntries_VersionTwoEntryWithExtendedFlag_IgnoresTheFlag()
    {
        byte[] index = GitFixture.Index(2, ("x", IdA, 0));
        index[12 + 60] |= 0x40;

        Assert.AreEqual(IdA, GitIndex.ReadEntries(index)["x"]);
    }

    [TestMethod]
    [DataRow("DIRX", 2u)]
    [DataRow("DIRC", 1u)]
    [DataRow("DIRC", 5u)]
    public void ReadEntries_WrongSignatureOrVersion_Throws(string signature, uint version)
    {
        byte[] index = [.. GitFixture.Ascii(signature), .. GitFixture.BigEndian(version), .. GitFixture.BigEndian(0)];

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndex.ReadEntries(index));
    }

    [TestMethod]
    public void ReadEntries_Truncated_Throws()
    {
        byte[] index = GitFixture.Index(2, ("x", IdA, 0));

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndex.ReadEntries(index[..50]));
    }

    [TestMethod]
    public void ReadEntries_PathWithoutNul_Throws()
    {
        byte[] index = GitFixture.Index(4, ("x", IdA, 0));

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndex.ReadEntries(index[..^1]));
    }

    [TestMethod]
    public void ReadEntries_VersionFourStripsTooMuch_Throws()
    {
        byte[] index = GitFixture.Index(4, ("x", IdA, 0));
        index[12 + 62] = 5;

        Assert.ThrowsExactly<InvalidDataException>(() => GitIndex.ReadEntries(index));
    }
}
