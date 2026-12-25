using Snip.Fd.Options;

namespace Snip.Fd;

/// <summary>How <see cref="FdSearchRoots"/> reports a search path that is not a directory, as fd 10.5.2 does.</summary>
[TestClass]
public sealed class FdSearchRootsTests
{
    private static string MissingPathError(string path)
    {
        string workingDirectory = Path.Join(Path.GetTempPath(), "snip-fd-roots-" + Guid.NewGuid().ToString("N"));
        using StringWriter error = new();
        List<string> roots = FdSearchRoots.Resolve(new FdOptions { SearchPaths = [path] }, workingDirectory, error);
        Assert.IsEmpty(roots);
        return error.ToString();
    }

    [TestMethod]
    public void Resolve_MissingWindowsPath_DoublesEachBackslash()
    {
        // fd 10.5.2 on Windows: fd -- x C:\missing
        Assert.AreEqual("[fd error]: Search path \"C:\\\\missing\" is not a directory.\n", MissingPathError("C:\\missing"));
    }

    [TestMethod]
    public void Resolve_MissingPathWithQuote_EscapesTheQuote()
    {
        Assert.AreEqual("[fd error]: Search path \"a\\\"b\" is not a directory.\n", MissingPathError("a\"b"));
    }

    [TestMethod]
    public void Resolve_MissingPathWithTabAndApostrophe_NamesTheTabAndKeepsTheApostrophe()
    {
        Assert.AreEqual("[fd error]: Search path \"a'b\\tc\" is not a directory.\n", MissingPathError("a'b\tc"));
    }

    [TestMethod]
    public void Resolve_MissingPathWithControlCharacter_WritesItAsUnicodeEscape()
    {
        Assert.AreEqual("[fd error]: Search path \"a\\u{1}b\" is not a directory.\n", MissingPathError("a\u0001b"));
    }

    [TestMethod]
    public void Resolve_MissingPathWithAccentAndSlash_KeepsThemAsTheyAre()
    {
        Assert.AreEqual("[fd error]: Search path \"é/x\" is not a directory.\n", MissingPathError("é/x"));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("./", @"C:\w\")]
    [DataRow(".", @"C:\w")]
    [DataRow(@"s\", @"C:\w\s\")]
    [DataRow("../s/t", @"C:\s\t")]
    [DataRow(@"C:\PROGRA~1", @"C:\PROGRA~1")]
    [DataRow(@"C:\", @"C:\")]
    [DataRow(@"\\server\share\s", @"\\server\share\s")]
    public void AbsoluteRoot_OnWindows_KeepsATrailingSeparatorAsFdDoes(string path, string expected) =>
        Assert.AreEqual(expected, FdSearchRoots.AbsoluteRoot(@"C:\w", path, isWindows: true));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("e ", @"C:\w\e")]
    [DataRow("e.", @"C:\w\e")]
    [DataRow("e./", @"C:\w\e\")]
    [DataRow(@"e \", @"C:\w\e \")]
    [DataRow(@"\\?\C:\t\e. ", @"C:\t\e. ")]
    [DataRow(@"\\?\UNC\server\share\e ", @"\\server\share\e ")]
    public void AbsoluteRoot_NameEndingInADotOrSpaceOnWindows_IsAsWindowsReadsIt(string path, string expected) =>
        Assert.AreEqual(expected, FdSearchRoots.AbsoluteRoot(@"C:\w", path, isWindows: true));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void AbsoluteRoot_OnAnotherDriveThanTheWorkingDirectory_StartsFromThatDrivesCurrentFolder()
    {
        string current = Environment.CurrentDirectory;
        string workingDirectory = current.StartsWith("C:", StringComparison.OrdinalIgnoreCase) ? @"D:\w" : @"C:\w";

        Assert.AreEqual(Path.Join(current, "s"), FdSearchRoots.AbsoluteRoot(workingDirectory, current[..2] + "s", isWindows: true));
    }

    [TestMethod]
    public void Resolve_MissingDash_IsReportedAsGiven()
    {
        Assert.AreEqual("[fd error]: Search path \"-\" is not a directory.\n", MissingPathError("-"));
    }

    [TestMethod]
    public void AbsoluteRoot_OnUnix_DropsATrailingSeparator()
    {
        Assert.AreEqual("/w/s", FdSearchRoots.AbsoluteRoot("/w", "s/", isWindows: false));
    }

    [TestMethod]
    public void RustDebugQuoted_CarriageReturnAndLineFeed_AreNamed()
    {
        Assert.AreEqual("\"a\\r\\nb\"", FdSearchRoots.RustDebugQuoted("a\r\nb"));
    }
}
