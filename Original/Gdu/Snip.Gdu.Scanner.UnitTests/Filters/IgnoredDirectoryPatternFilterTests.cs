namespace Snip.Gdu.Scanner.Filters;

[TestClass]
public sealed class IgnoredDirectoryPatternFilterTests
{
    [TestMethod]
    public void Create_NoPattern_GivesNoFilter()
    {
        Assert.IsNull(IgnoredDirectoryPatternFilter.Create([], string.Empty, string.Empty, [], new InMemoryScanFileSystem()));
    }

    // Measured with gdu 6.0.0: gdu -npa -I <pattern> t prints "Error: " and this, and exits 1.
    [TestMethod]
    [DataRow("(", "error parsing regexp: missing closing ): `(`")]
    [DataRow("a[b", "error parsing regexp: missing closing ]: `[b`")]
    [DataRow(@"a\q", @"error parsing regexp: invalid escape sequence: `\q`")]
    [DataRow(@"(a)\1", @"error parsing regexp: invalid escape sequence: `\1`")]
    [DataRow("a(?=b)", "error parsing regexp: invalid or unsupported Perl syntax: `(?=`")]
    [DataRow("(?<=a)b", "error parsing regexp: invalid named capture: `(?<=a)b`")]
    public void Create_PatternRe2Refuses_GivesGdusMessage(string pattern, string expected)
    {
        ScanFilterException failure = Assert.ThrowsExactly<ScanFilterException>(() => IgnoredDirectoryPatternFilter.Create([pattern], string.Empty, string.Empty, [], new InMemoryScanFileSystem()));

        Assert.AreEqual(expected, failure.Message);
    }

    [TestMethod]
    public void Create_UnclosedQuoteSwallowingTheCombinedPattern_GivesGdusMessageForTheWhole()
    {
        ScanFilterException failure = Assert.ThrowsExactly<ScanFilterException>(() => IgnoredDirectoryPatternFilter.Create([@"a\Q"], string.Empty, string.Empty, [], new InMemoryScanFileSystem()));

        Assert.AreEqual(@"error parsing regexp: missing closing ): `^(?:(a\Q)|(?:/work/a\\Q))$`", failure.Message);
    }

    // Measured with gdu 6.0.0: gdu -npa -I \p{Greek} t is accepted.
    [TestMethod]
    public void IncludesDirectory_UnicodeScriptClass_LeavesOutItsLetters()
    {
        IgnoredDirectoryPatternFilter filter = IgnoredDirectoryPatternFilter.Create([@"/r/\p{Greek}"], string.Empty, string.Empty, [], new InMemoryScanFileSystem())!;

        Assert.IsFalse(filter.IncludesDirectory(Directory("/r/α")));
        Assert.IsTrue(filter.IncludesDirectory(Directory("/r/a")));
    }

    [TestMethod]
    public void IncludesDirectory_Re2SyntaxDotNetReadsDifferently_MatchesAsGduDoes()
    {
        IgnoredDirectoryPatternFilter filter = IgnoredDirectoryPatternFilter.Create([@"(?P<name>/r/\w+)", "/s$"], string.Empty, string.Empty, [], new InMemoryScanFileSystem())!;

        Assert.IsFalse(filter.IncludesDirectory(Directory("/r/x_1")));
        Assert.IsTrue(filter.IncludesDirectory(Directory("/r/é")));
        Assert.IsFalse(filter.IncludesDirectory(Directory("/s")));
        Assert.IsTrue(filter.IncludesDirectory(Directory("/s\n")));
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

            Assert.AreEqual($"invalid pattern \"(\" on line 4 of {file}: error parsing regexp: missing closing ): `(`", failure.Message);
        }
        finally
        {
            File.Delete(file);
        }
    }

    // As gdu 6.0.0: each pattern of -X is compiled before the next line is read, and a line too long is an error wherever it is.
    [TestMethod]
    [DataRow("(\n", "", "invalid pattern \"(\" on line 1 of {0}: error parsing regexp: missing closing ): `(`")]
    [DataRow("ok\n", "\n(", "bufio.Scanner: token too long")]
    [DataRow("ok\n#", "", "bufio.Scanner: token too long")]
    public void Create_IgnoreFileWithALineTooLong_GivesTheFirstErrorGduFinds(string before, string after, string expected)
    {
        string file = TemporaryFile(before + new string('a', 70_000) + after);
        try
        {
            ScanFilterException failure = Assert.ThrowsExactly<ScanFilterException>(() => IgnoredDirectoryPatternFilter.Create([], file, string.Empty, [], new InMemoryScanFileSystem()));

            Assert.AreEqual(string.Format(System.Globalization.CultureInfo.InvariantCulture, expected, file), failure.Message);
        }
        finally
        {
            File.Delete(file);
        }
    }

    // Longer than a path may be on Windows, where gdu leaves out the pattern's absolute twin and keeps the pattern.
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void IncludesDirectory_PatternLongerThanAPath_StillMatches(bool gitignore)
    {
        string name = new('a', 40_000);
        string file = TemporaryFile(name + "\nother");
        try
        {
            IgnoredDirectoryPatternFilter filter = IgnoredDirectoryPatternFilter.Create([], gitignore ? string.Empty : file, gitignore ? file : string.Empty, [], new SystemScanFileSystem())!;

            Assert.IsFalse(filter.IncludesDirectory(Directory(name)));
            Assert.IsFalse(filter.IncludesDirectory(Directory("other")));
            Assert.IsTrue(filter.IncludesDirectory(Directory("a")));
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
    [DataRow(false)]
    [DataRow(true)]
    public void IncludesDirectory_UnicodeScriptClassInAFile_LeavesOutItsLetters(bool gitignore)
    {
        string file = TemporaryFile(@"[\p{Greek}]");
        try
        {
            IgnoredDirectoryPatternFilter filter = IgnoredDirectoryPatternFilter.Create(
                [], gitignore ? string.Empty : file, gitignore ? file : string.Empty, [], new InMemoryScanFileSystem())!;

            Assert.IsFalse(filter.IncludesDirectory(Directory("α")));
            Assert.IsTrue(filter.IncludesDirectory(Directory("a")));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void IncludesDirectory_PatternAndGitignore_LeavesOutWhatEitherMatches()
    {
        string file = TemporaryFile("# only a comment\nbuild\n");
        try
        {
            IgnoredDirectoryPatternFilter filter = IgnoredDirectoryPatternFilter.Create(["/r/x"], string.Empty, file, [], new InMemoryScanFileSystem())!;

            Assert.IsFalse(filter.IncludesDirectory(Directory("/r/x")));
            Assert.IsFalse(filter.IncludesDirectory(Directory("/r/build")));
            Assert.IsTrue(filter.IncludesDirectory(Directory("/r/y")));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void Create_GitignoreOfCommentsOnly_GivesNoFilter()
    {
        string file = TemporaryFile("# only a comment\n");
        try
        {
            Assert.IsNull(IgnoredDirectoryPatternFilter.Create([], string.Empty, file, [], new InMemoryScanFileSystem()));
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

            Assert.AreEqual($"invalid pattern \"[z-a]\" on line 1 of {file}: error parsing regexp: invalid character class range: `z-a`", failure.Message);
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
    [DataRow(" ", true, "The system cannot find the path specified.")]
    [DataRow("a\0b", true, "invalid argument")]
    [DataRow("a\0b", false, "invalid argument")]
    public void Create_IgnoreFilePathNoFileCanHave_GivesGosOpenError(string path, bool windows, string reason)
    {
        InMemoryScanFileSystem disk = new(windows);

        Assert.AreEqual($"open {path}: {reason}", Assert.ThrowsExactly<ScanFilterException>(() => IgnoredDirectoryPatternFilter.Create([], path, string.Empty, [], disk)).Message);
        Assert.AreEqual($"open {path}: {reason}", Assert.ThrowsExactly<ScanFilterException>(() => IgnoredDirectoryPatternFilter.Create([], string.Empty, path, [], disk)).Message);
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
