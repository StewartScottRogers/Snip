using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

namespace Snip.Csvkit.Arguments.UnitTests.Common.WindowsArgumentExpansion;

/// <summary>Pins CPython 3.14.11's <c>glob.glob(pathname, recursive=True)</c> on Windows (<c>Lib/glob.py</c> lines 16-274), read from the source.</summary>
[TestClass]
public sealed class NtGlobTests
{
    private static readonly FakeArgumentFileSystem FileSystem = new(
        "b.csv",
        "a.CSV",
        ".hidden.csv",
        "notes.txt",
        @"data\one.csv",
        @"data\deep\two.csv",
        @"data\.git\three.csv",
        @"empty\",
        @"C:\top\x.csv",
        @"\\server\share\y.csv");

    [TestMethod]
    [DataRow("*.csv", "b.csv|a.CSV")]
    [DataRow("[ab].csv", "b.csv|a.CSV")]
    [DataRow(".*", ".hidden.csv")]
    [DataRow("data/*", @"data\one.csv|data\deep")]
    [DataRow(@"DATA\*.csv", @"DATA\one.csv")]
    [DataRow(@"*\one.csv", @"data\one.csv")]
    [DataRow(@"d*\d*\*.csv", @"data\deep\two.csv")]
    [DataRow(@"e*\", @"empty\")]
    [DataRow(@"n*\", "")]
    [DataRow(@"C:\top\*", @"C:\top\x.csv")]
    [DataRow(@"C:\t*\x.csv", @"C:\top\x.csv")]
    [DataRow(@"\\server\share\*", @"\\server\share\y.csv")]
    [DataRow("*.json", "")]
    [DataRow(@"missing\*", "")]
    public void Match_Wildcards_FindsPathsInDirectoryOrder(string pattern, string expected)
    {
        AssertMatches(pattern, expected);
    }

    // Lines 81-87 (the empty first match), 170-175 and 218-226.
    [TestMethod]
    [DataRow(@"data\**", @"data\|data\one.csv|data\deep|data\deep\two.csv")]
    [DataRow(@"data\**\*.csv", @"data\one.csv|data\deep\two.csv")]
    [DataRow(@"**\t*.csv", @"data\deep\two.csv")]
    [DataRow(@"**\b.csv", "b.csv")]
    [DataRow(@"missing\**", "")]
    [DataRow("data**", "data")]
    public void Match_DoubleAsteriskSegment_FindsAnyDepth(string pattern, string expected)
    {
        AssertMatches(pattern, expected);
    }

    [TestMethod]
    public void Match_DoubleAsteriskAlone_LeavesOutTheCurrentDirectory()
    {
        FakeArgumentFileSystem fileSystem = new(@"a\b", "c");

        IReadOnlyList<string> matches = new NtGlob(fileSystem).Match("**");

        CollectionAssert.AreEqual(new[] { "a", @"a\b", "c" }, matches.ToArray());
    }

    // Lines 111-118: \\?\* is a whole UNC drive, whose wildcard characters are literal.
    [TestMethod]
    public void Match_WildcardInTheDrive_IsLiteral()
    {
        AssertMatches(@"\\?\*", "");
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("b.csv")]
    [DataRow("missing.csv")]
    public void Match_NoWildcard_FindsNothingToReplace(string pattern)
    {
        AssertMatches(pattern, "");
    }

    private static void AssertMatches(string pattern, string expected)
    {
        Assert.AreEqual(expected, string.Join('|', new NtGlob(FileSystem).Match(pattern)));
    }
}
