using Snip.Duff.Grouping;

namespace Snip.Duff;

// Expected behaviour is duff 0.5.2 src/duffdriver.c stat_path, process_path and process_directory,
// and src/duffutil.c read_path and kill_trailing_slashes.
[TestClass]
public sealed class DuffPathCollectorTests
{
    [TestMethod]
    public void Directory_WithoutRecursion_IsSkippedWithWarning()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("d").AddFile("d/a", "x");

        (IReadOnlyList<DuffFileEntry> entries, string error) = Collect(fileSystem, new DuffOptions(), "d/");

        Assert.AreEqual(0, entries.Count);
        Assert.AreEqual("duff: d is a directory; skipping\n", error);
    }

    [TestMethod]
    public void Recursion_SkipsHiddenNamesUnlessAll()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("d").AddFile("d/a", "x").AddFile("d/.h", "x").AddDirectory("d/s").AddFile("d/s/b", "y");

        (IReadOnlyList<DuffFileEntry> plain, _) = Collect(fileSystem, new DuffOptions { Recursive = true }, "d");
        (IReadOnlyList<DuffFileEntry> all, _) = Collect(fileSystem, new DuffOptions { Recursive = true, AllFiles = true }, "d");

        CollectionAssert.AreEqual(new[] { "d/a", "d/s/b" }, plain.Select(entry => entry.Path).ToArray());
        CollectionAssert.AreEqual(new[] { "d/a", "d/.h", "d/s/b" }, all.Select(entry => entry.Path).ToArray());
    }

    [TestMethod]
    public void Recursion_DotAndDotDotNamesAreNeverEntered()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("d").AddFile("d/.", "x").AddFile("d/..", "x");

        (IReadOnlyList<DuffFileEntry> entries, _) = Collect(fileSystem, new DuffOptions { Recursive = true, AllFiles = true }, "d");

        Assert.AreEqual(0, entries.Count);
    }

    [TestMethod]
    public void Recursion_ADirectoryMetTwiceIsWalkedOnce()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("d").AddFile("d/a", "x");

        (IReadOnlyList<DuffFileEntry> entries, _) = Collect(fileSystem, new DuffOptions { Recursive = true }, "d", "d");

        Assert.AreEqual(1, entries.Count);
    }

    [TestMethod]
    public void Recursion_ADirectoryWithoutIdentityIsWalkedEachTime()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("u/a", "x");
        UnidentifiedDirectory directory = new(fileSystem);

        (IReadOnlyList<DuffFileEntry> entries, _) = Collect(directory, new DuffOptions { Recursive = true }, "u", "u");

        Assert.AreEqual(2, entries.Count);
    }

    [TestMethod]
    public void UnreadableDirectory_WarnsUnlessQuiet()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("d").AddFailure("list:d", new UnauthorizedAccessException());

        (_, string error) = Collect(fileSystem, new DuffOptions { Recursive = true }, "d");
        (_, string quiet) = Collect(fileSystem, new DuffOptions { Recursive = true, Quiet = true }, "d");

        Assert.AreEqual("duff: d: Permission denied\n", error);
        Assert.AreEqual(string.Empty, quiet);
    }

    [TestMethod]
    public void MissingPath_WarnsUnlessQuiet_AndEmptyPathIsSilent()
    {
        (_, string error) = Collect(new FakeDuffFileSystem(), new DuffOptions(), "gone", string.Empty);
        (_, string quiet) = Collect(new FakeDuffFileSystem(), new DuffOptions { Quiet = true }, "gone");

        Assert.AreEqual("duff: gone: No such file or directory\n", error);
        Assert.AreEqual(string.Empty, quiet);
    }

    [TestMethod]
    [DataRow(DuffPathKind.NamedPipe, "a named pipe")]
    [DataRow(DuffPathKind.BlockDevice, "a block device")]
    [DataRow(DuffPathKind.CharacterDevice, "a character device")]
    [DataRow(DuffPathKind.Socket, "a socket")]
    public void SpecialFile_IsSkippedWithWarningUnlessQuiet(DuffPathKind kind, string description)
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddSpecial("s", kind);

        (_, string error) = Collect(fileSystem, new DuffOptions(), "s");
        (_, string quiet) = Collect(fileSystem, new DuffOptions { Quiet = true }, "s");

        Assert.AreEqual($"duff: s is {description}; skipping\n", error);
        Assert.AreEqual(string.Empty, quiet);
    }

    [TestMethod]
    public void UnknownFileType_IsFatal()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddSpecial("w", DuffPathKind.Unknown);

        DuffFatalException fatal = Assert.ThrowsExactly<DuffFatalException>(() => Collect(fileSystem, new DuffOptions(), "w"));

        Assert.AreEqual("This cannot happen", fatal.Message);
    }

    [TestMethod]
    public void Links_AreFollowedOnlyAsTheSymlinkModeSays()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem()
            .AddDirectory("d").AddFile("t", "x").AddLink("d/l", "t").AddLink("top", "t").AddLink("dirlink", "d").AddLink("dangling", "nowhere");

        Assert.AreEqual("d/l top", Paths(fileSystem, DuffSymlinkMode.All));
        Assert.AreEqual("top", Paths(fileSystem, DuffSymlinkMode.Arguments));
        Assert.AreEqual(string.Empty, Paths(fileSystem, DuffSymlinkMode.None));
        (_, string error) = Collect(fileSystem, new DuffOptions { SymlinkMode = DuffSymlinkMode.All }, "dangling");
        Assert.AreEqual("duff: dangling: No such file or directory\n", error);
    }

    [TestMethod]
    [DataRow("a///", "a")]
    [DataRow("/", "/")]
    [DataRow("//", "/")]
    [DataRow("a/b", "a/b")]
    [DataRow("", "")]
    public void KillTrailingSlashes_KeepsALoneLeadingSlash(string path, string expected)
    {
        Assert.AreEqual(expected, DuffPathCollector.KillTrailingSlashes(path));
    }

    [TestMethod]
    [DataRow("a\nb\n", '\n', "a|b")]
    [DataRow("a\nb", '\n', "a|b")]
    [DataRow("a\n\nb c\0", '\0', "a\n\nb c")]
    [DataRow("a\n\n", '\n', "a|")]
    [DataRow("", '\n', "")]
    public void ReadPaths_SplitsOnTheTerminator(string input, char terminator, string expected)
    {
        using StringReader reader = new(input);

        Assert.AreEqual(expected, string.Join('|', DuffPathCollector.ReadPaths(reader, terminator)));
    }

    private static string Paths(FakeDuffFileSystem fileSystem, DuffSymlinkMode mode)
    {
        (IReadOnlyList<DuffFileEntry> entries, _) = Collect(fileSystem, new DuffOptions { SymlinkMode = mode, Recursive = true }, "d", "top", "dirlink");
        return string.Join(' ', entries.Select(entry => entry.Path));
    }

    private static (IReadOnlyList<DuffFileEntry> Entries, string Error) Collect(IDuffFileSystem fileSystem, DuffOptions options, params string[] paths)
    {
        using StringWriter error = new();
        IReadOnlyList<DuffFileEntry> entries = new DuffPathCollector(options, fileSystem, error).Collect(paths);
        return (entries, error.ToString());
    }

    private sealed class UnidentifiedDirectory(FakeDuffFileSystem files) : IDuffFileSystem
    {
        public DuffPathStatus GetStatus(string path, bool followLink) =>
            path == "u" ? new DuffPathStatus(DuffPathKind.Directory, 0, null) : files.GetStatus(path, followLink);

        public IReadOnlyList<string> ListNames(string directory) => ["a"];
    }
}
