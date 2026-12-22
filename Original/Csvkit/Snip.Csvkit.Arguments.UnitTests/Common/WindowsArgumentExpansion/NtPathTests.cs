using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

namespace Snip.Csvkit.Arguments.UnitTests.Common.WindowsArgumentExpansion;

/// <summary>Pins CPython 3.14.11's <c>ntpath.splitroot</c> (lines 174-216), <c>split</c> (224-237) and <c>join</c> (99-137), read from the source.</summary>
[TestClass]
public sealed class NtPathTests
{
    [TestMethod]
    [DataRow("", "", "", "")]
    [DataRow("a", "", "", "a")]
    [DataRow(@"Windows\x", "", "", @"Windows\x")]
    [DataRow(@"\Windows", "", @"\", "Windows")]
    [DataRow("/Windows", "", "/", "Windows")]
    [DataRow("X:", "X:", "", "")]
    [DataRow("X:Windows", "X:", "", "Windows")]
    [DataRow("X:/Windows", "X:", "/", "Windows")]
    [DataRow(@"\\server\share\dir", @"\\server\share", @"\", "dir")]
    [DataRow("//server/share/dir", "//server/share", "/", "dir")]
    [DataRow(@"\\server\share", @"\\server\share", "", "")]
    [DataRow(@"\\server", @"\\server", "", "")]
    [DataRow(@"\\?\unc\server\share\dir", @"\\?\unc\server\share", @"\", "dir")]
    [DataRow(@"\\?\C:\dir", @"\\?\C:", @"\", "dir")]
    public void SplitRoot_Path_GivesDriveRootAndTail(string path, string drive, string root, string tail)
    {
        Assert.AreEqual((drive, root, tail), NtPath.SplitRoot(path));
    }

    [TestMethod]
    [DataRow("a", "", "a")]
    [DataRow(@"a\", "a", "")]
    [DataRow(@"a/b\\c", "a/b", "c")]
    [DataRow(@"C:\a", @"C:\", "a")]
    [DataRow("C:a", "C:", "a")]
    [DataRow(@"\\?\*", @"\\?\*", "")]
    public void Split_Path_GivesHeadAndTail(string path, string head, string tail)
    {
        Assert.AreEqual((head, tail), NtPath.Split(path));
    }

    [TestMethod]
    [DataRow("", "a", "a")]
    [DataRow("a", "b", @"a\b")]
    [DataRow("a/", "b", "a/b")]
    [DataRow("a", "", @"a\")]
    [DataRow(@"C:\a", "b", @"C:\a\b")]
    [DataRow(@"C:\", "b", @"C:\b")]
    [DataRow("C:", "b", "C:b")]
    [DataRow("C:", @"\b", @"C:\b")]
    [DataRow(@"C:\a", @"D:\b", @"D:\b")]
    [DataRow(@"C:\a", "D:b", "D:b")]
    [DataRow(@"C:\a", "c:b", @"c:\a\b")]
    [DataRow(@"\\server\share", "b", @"\\server\share\b")]
    public void Join_TwoPaths_FollowsNtpath(string first, string second, string expected)
    {
        Assert.AreEqual(expected, NtPath.Join(first, second));
    }
}
