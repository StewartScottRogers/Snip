namespace Snip.Gdu.Scanner.Filters;

[TestClass]
public sealed class IgnoredDirectoryPatternFilterTests
{
    [TestMethod]
    public void Create_NoPattern_GivesNoFilter()
    {
        Assert.IsNull(IgnoredDirectoryPatternFilter.Create([], string.Empty, string.Empty, [], new InMemoryScanFileSystem()));
    }

    [TestMethod]
    public void Create_InvalidRegularExpression_GivesAParseError()
    {
        ScanFilterException failure = Assert.ThrowsExactly<ScanFilterException>(() => IgnoredDirectoryPatternFilter.Create(["("], string.Empty, string.Empty, [], new InMemoryScanFileSystem()));

        Assert.StartsWith("error parsing regexp: ", failure.Message);
    }

    [TestMethod]
    public void IncludesDirectory_AbsolutePatternOffWindows_MatchesItsRelativeTwinToo()
    {
        IgnoredDirectoryPatternFilter filter = IgnoredDirectoryPatternFilter.Create(["/r/x"], string.Empty, string.Empty, [], new InMemoryScanFileSystem())!;

        Assert.IsFalse(filter.IncludesDirectory(Directory("r/x")));
        Assert.IsFalse(filter.IncludesDirectory(Directory("/r/x")));
        Assert.IsTrue(filter.IncludesDirectory(Directory("/r/xy")));
        Assert.IsTrue(filter.IncludesFile(Directory("/r/x")));
    }

    [TestMethod]
    public void Create_IgnoreFileWithCommentsAndInvalidLine_NamesTheLine()
    {
        string file = TemporaryFile("# comment\n\n  ok  \n(\n");
        try
        {
            ScanFilterException failure = Assert.ThrowsExactly<ScanFilterException>(() => IgnoredDirectoryPatternFilter.Create([], file, string.Empty, [], new InMemoryScanFileSystem()));

            Assert.StartsWith($"invalid pattern \"(\" on line 4 of {file}: error parsing regexp: ", failure.Message);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    [DataRow("!keep", "negated pattern \"!keep\" on line 1 of {0} is not supported: gdu prunes whole directories, so an already ignored directory cannot be un-ignored; remove the line or drop the pattern it negates")]
    [DataRow("/", "invalid pattern \"/\" on line 1 of {0}: pattern has no name to match")]
    [DataRow("**", "invalid pattern \"**\" on line 1 of {0}: pattern matches every directory, which would hide the whole scan")]
    public void Create_GitignoreLineGduRefuses_GivesGduMessage(string line, string expected)
    {
        string file = TemporaryFile(line);
        try
        {
            ScanFilterException failure = Assert.ThrowsExactly<ScanFilterException>(() => IgnoredDirectoryPatternFilter.Create([], string.Empty, file, [], new InMemoryScanFileSystem()));

            Assert.AreEqual(string.Format(System.Globalization.CultureInfo.InvariantCulture, expected, file), failure.Message);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void Create_GitignoreClassInReverseOrder_GivesAnInvalidPatternError()
    {
        string file = TemporaryFile("[z-a]");
        try
        {
            ScanFilterException failure = Assert.ThrowsExactly<ScanFilterException>(() => IgnoredDirectoryPatternFilter.Create([], string.Empty, file, [], new InMemoryScanFileSystem()));

            Assert.StartsWith($"invalid pattern \"[z-a]\" on line 1 of {file}: ", failure.Message);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void Create_MissingIgnoreFileOnWindows_GivesGosOpenError()
    {
        string missing = Path.Join(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        ScanFilterException failure = Assert.ThrowsExactly<ScanFilterException>(() => IgnoredDirectoryPatternFilter.Create([], missing, string.Empty, [], new InMemoryScanFileSystem(windows: true)));

        Assert.AreEqual($"open {missing}: The system cannot find the file specified.", failure.Message);
    }

    [TestMethod]
    public void Create_MissingGitignoreFileOffWindows_GivesGosOpenError()
    {
        string missing = Path.Join(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        ScanFilterException failure = Assert.ThrowsExactly<ScanFilterException>(() => IgnoredDirectoryPatternFilter.Create([], string.Empty, missing, [], new InMemoryScanFileSystem()));

        Assert.AreEqual($"open {missing}: no such file or directory", failure.Message);
    }

    [TestMethod]
    public void Create_NullArgument_Throws()
    {
        InMemoryScanFileSystem disk = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => IgnoredDirectoryPatternFilter.Create(null!, string.Empty, string.Empty, [], disk));
        Assert.ThrowsExactly<ArgumentNullException>(() => IgnoredDirectoryPatternFilter.Create([], null!, string.Empty, [], disk));
        Assert.ThrowsExactly<ArgumentNullException>(() => IgnoredDirectoryPatternFilter.Create([], string.Empty, null!, [], disk));
        Assert.ThrowsExactly<ArgumentNullException>(() => IgnoredDirectoryPatternFilter.Create([], string.Empty, string.Empty, null!, disk));
        Assert.ThrowsExactly<ArgumentNullException>(() => IgnoredDirectoryPatternFilter.Create([], string.Empty, string.Empty, [], null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => IgnoredDirectoryPatternFilter.Create(["x"], string.Empty, string.Empty, [], disk)!.IncludesDirectory(null!));
    }

    private static ScanEntry Directory(string path) => new("x", path, ScanEntryKind.Directory, 0, 0, DateTimeOffset.UnixEpoch);

    private static string TemporaryFile(string content)
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, content);
        return path;
    }
}
