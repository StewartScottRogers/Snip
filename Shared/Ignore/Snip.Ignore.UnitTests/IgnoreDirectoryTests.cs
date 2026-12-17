using Snip.Globset;

namespace Snip.Ignore;

/// <summary>Expected answers were measured on ripgrep 15.1.0 with <c>rg --files</c>, not on the pinned 16.0.0.</summary>
[TestClass]
public sealed class IgnoreDirectoryTests
{
    private static readonly IgnoreOptions Everything = new()
    {
        CustomFileNames = [".fdignore", ".rgignore"],
        GlobalGitIgnoreFile = "/home/ignore",
        ExplicitIgnoreFiles = ["explicit"],
    };

    private static readonly string[] KindsFromTheHighest =
        ["/w/.fdignore", "/w/.rgignore", "/w/.ignore", "/w/.gitignore", "/w/.git/info/exclude", "/home/ignore", "/w/explicit"];

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    [DataRow(5)]
    public void Match_WhenTwoKindsDisagree_TheHigherKindDecides(int higher)
    {
        FakeIgnoreFileSystem keeps = Repository().File(KindsFromTheHighest[higher], "!a").File(KindsFromTheHighest[higher + 1], "a");
        FakeIgnoreFileSystem ignores = Repository().File(KindsFromTheHighest[higher], "a").File(KindsFromTheHighest[higher + 1], "!a");

        Assert.AreEqual(IgnoreMatch.Whitelisted, Open(keeps, Everything).Match("a", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.Ignored, Open(ignores, Everything).Match("a", isDirectory: false));
    }

    [TestMethod]
    public void Match_WhenTheLowestKindIsAlone_ItDecides() =>
        Assert.AreEqual(IgnoreMatch.Ignored, Open(Repository().File("/w/explicit", "a"), Everything).Match("a", isDirectory: false));

    [TestMethod]
    [DataRow("/w/.gitignore", "/w/s/.gitignore", IgnoreMatch.Whitelisted, DisplayName = "Within a kind the nearest file decides")]
    [DataRow("/w/.ignore", "/w/s/.gitignore", IgnoreMatch.Ignored, DisplayName = "A higher kind further up beats a lower kind nearby")]
    [DataRow("/w/.rgignore", "/w/s/.ignore", IgnoreMatch.Ignored, DisplayName = "A custom file further up beats a nearby .ignore")]
    [DataRow("/w/.ignore", "/w/s/.rgignore", IgnoreMatch.Whitelisted, DisplayName = "A nearby custom file beats .ignore further up")]
    public void Match_InAChildDirectory_WeighsKindBeforeNesting(string ignoring, string keeping, IgnoreMatch expected)
    {
        FakeIgnoreFileSystem files = Repository().File(ignoring, "a").File(keeping, "!a");

        Assert.AreEqual(expected, Open(files, Everything).OpenChild("s").Match("a", isDirectory: false));
        Assert.AreEqual(expected, Open(files, Everything, "/w/s").Match("a", isDirectory: false));
    }

    [TestMethod]
    public void Match_WithAnAnchoredPattern_IsRelativeToItsFilesDirectory()
    {
        FakeIgnoreFileSystem files = Repository().File("/w/.gitignore", "/d/e/a\n/e/b");

        foreach (IgnoreDirectory directory in new[] { Open(files, Everything).OpenChild("d").OpenChild("e"), Open(files, Everything, "/w/d/e") })
        {
            Assert.AreEqual(IgnoreMatch.Ignored, directory.Match("a", isDirectory: false));
            Assert.AreEqual(IgnoreMatch.None, directory.Match("b", isDirectory: false));
        }
    }

    [TestMethod]
    public void Match_WhenTheSearchRootItselfIsIgnored_KeepsItsEntries() =>
        Assert.AreEqual(IgnoreMatch.None, Open(Repository().File("/w/.gitignore", "d/"), Everything, "/w/d").Match("a", isDirectory: false));

    [TestMethod]
    [DataRow(".git", true, IgnoreMatch.Ignored)]
    [DataRow(".jj", true, IgnoreMatch.Ignored)]
    [DataRow("other", true, IgnoreMatch.None)]
    [DataRow("other", false, IgnoreMatch.Ignored)]
    public void Match_WithGitFiles_AppliesThemOnlyInARequiredRepository(string marker, bool requiresRepository, IgnoreMatch expected)
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().Directory("/w/" + marker).File("/w/.gitignore", "a").File("/home/ignore", "b");
        IgnoreDirectory directory = Open(files, Everything with { RequireGitRepository = requiresRepository });

        Assert.AreEqual(expected, directory.Match("a", isDirectory: false));
        Assert.AreEqual(expected, directory.Match("b", isDirectory: false));
    }

    [TestMethod]
    [DataRow(true, IgnoreMatch.None)]
    [DataRow(false, IgnoreMatch.Ignored)]
    public void Match_InARepositoryInsideAnother_TheOuterGitFilesStopAtIt(bool requiresRepository, IgnoreMatch expected)
    {
        FakeIgnoreFileSystem files = Repository().Directory("/w/s/.git").File("/w/.gitignore", "a").File("/w/.git/info/exclude", "b").File("/w/.ignore", "c");
        IgnoreOptions options = Everything with { RequireGitRepository = requiresRepository };

        foreach (IgnoreDirectory directory in new[] { Open(files, options).OpenChild("s"), Open(files, options, "/w/s") })
        {
            Assert.AreEqual(expected, directory.Match("a", isDirectory: false));
            Assert.AreEqual(expected, directory.Match("b", isDirectory: false));
            Assert.AreEqual(IgnoreMatch.Ignored, directory.Match("c", isDirectory: false));
        }
    }

    [TestMethod]
    public void Match_WithoutParentDirectories_StillSeesTheRepositoryAbove()
    {
        FakeIgnoreFileSystem files = Repository().File("/w/.gitignore", "a").File("/w/.ignore", "a").File("/w/s/.gitignore", "b");
        IgnoreDirectory directory = Open(files, Everything with { UseParentDirectories = false }, "/w/s");

        Assert.AreEqual(IgnoreMatch.None, directory.Match("a", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.Ignored, directory.Match("b", isDirectory: false));
    }

    [TestMethod]
    public void Match_WithEverySwitchOff_AppliesNoDirectoryFile()
    {
        FakeIgnoreFileSystem files = Repository().File("/w/.ignore", "a").File("/w/.gitignore", "a").File("/w/.git/info/exclude", "a");
        IgnoreOptions options = new() { UseDotIgnore = false, UseGitIgnore = false, UseGitExclude = false };

        Assert.AreEqual(IgnoreMatch.None, Open(files, options).Match("a", isDirectory: false));
    }

    [TestMethod]
    [DataRow("", "/s/a", "s", IgnoreMatch.Ignored)]
    [DataRow(".", "/s/a", "s", IgnoreMatch.Ignored)]
    [DataRow("./s", "/s/a", null, IgnoreMatch.Ignored)]
    [DataRow("s", "/s/a", null, IgnoreMatch.Ignored)]
    [DataRow("/w/s", "/s/a", null, IgnoreMatch.Ignored)]
    [DataRow("s/../s", "/s/a", null, IgnoreMatch.None)]
    [DataRow("../o", "/../o/a", null, IgnoreMatch.Ignored)]
    [DataRow("../o", "/o/a", null, IgnoreMatch.None)]
    [DataRow("../o", "a", null, IgnoreMatch.Ignored)]
    [DataRow("/o", "a", null, IgnoreMatch.Ignored)]
    public void Match_WithAnExplicitFile_AnchorsItToTheWorkingDirectory(string searchRoot, string pattern, string? child, IgnoreMatch expected)
    {
        IgnoreDirectory directory = Open(new FakeIgnoreFileSystem().File("/w/explicit", pattern), Everything, searchRoot);

        Assert.AreEqual(expected, (child is null ? directory : directory.OpenChild(child)).Match("a", isDirectory: false));
    }

    [TestMethod]
    public void Match_WithTwoExplicitFiles_TheLaterDecides()
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/w/1", "a").File("/w/2", "!a");

        Assert.AreEqual(IgnoreMatch.Whitelisted, Open(files, new IgnoreOptions { ExplicitIgnoreFiles = ["1", "2"] }).Match("a", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.Ignored, Open(files, new IgnoreOptions { ExplicitIgnoreFiles = ["2", "1"] }).Match("a", isDirectory: false));
    }

    [TestMethod]
    public void Match_WhenCaseInsensitive_ReachesEveryFileButTheExplicitOnes()
    {
        FakeIgnoreFileSystem files = Repository().File("/w/.ignore", "A").File("/home/ignore", "B").File("/w/explicit", "C");
        IgnoreDirectory directory = Open(files, Everything with { CaseInsensitive = true });

        Assert.AreEqual(IgnoreMatch.Ignored, directory.Match("a", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.Ignored, directory.Match("b", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.None, directory.Match("c", isDirectory: false));
    }

    [TestMethod]
    [DataRow("gitdir: ../real/.git/worktrees/x\nmore", "../..\n", true, DisplayName = "A relative gitdir starts at the working directory")]
    [DataRow("gitdir: /real/.git/worktrees/x", "/real/.git\r\n", true, DisplayName = "Both paths may be full")]
    [DataRow("gitdir:/real/.git/worktrees/x\n", "../..\n", false, DisplayName = "The space after gitdir: is needed")]
    [DataRow("gitdir: /real/.git/worktrees/x\n", null, false, DisplayName = "Without commondir there is no exclude file")]
    public void Match_InALinkedWorktree_AppliesTheMainRepositorysExclude(string dotGit, string? commonDirectory, bool isApplied)
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/w/.git", dotGit).File("/real/.git/info/exclude", "a").File("/w/.gitignore", "b");
        if (commonDirectory is not null)
        {
            files.File("/real/.git/worktrees/x/commondir", commonDirectory);
        }

        IgnoreDirectory directory = Open(files, Everything);

        Assert.AreEqual(isApplied ? IgnoreMatch.Ignored : IgnoreMatch.None, directory.Match("a", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.Ignored, directory.Match("b", isDirectory: false));
    }

    [TestMethod]
    [DataRow(".h", false, false, true)]
    [DataRow("h", true, false, true)]
    [DataRow("h", false, false, false)]
    [DataRow(".h", true, true, false)]
    [DataRow(".kept", true, false, false)]
    [DataRow("ignored", false, true, true)]
    public void IsSkipped_WithHiddenAndIgnoredEntries_LetsANegationKeepAHiddenOne(string name, bool hasHiddenAttribute, bool includesHidden, bool expected)
    {
        IgnoreDirectory directory = Open(new FakeIgnoreFileSystem().File("/w/.ignore", "ignored\n!.kept"), new IgnoreOptions { IncludeHidden = includesHidden });

        Assert.AreEqual(expected, directory.IsSkipped(name, isDirectory: false, hasHiddenAttribute));
    }

    [TestMethod]
    public void Errors_ForBadLines_AreReportedByTheDirectoryThatLoadsThem()
    {
        FakeIgnoreFileSystem files = Repository().File("/w/.ignore", "{a").File("/w/s/.ignore", "{b").File("/w/s/t/.ignore", "{c").File("/w/explicit", "{d").File("/home/ignore", "{e");

        IgnoreDirectory root = Open(files, Everything, "/w/s");
        IgnoreDirectory child = root.OpenChild("t");

        CollectionAssert.AreEqual(new[] { "{a", "{b", "{d" }, root.Errors.Select(error => error.Line).ToArray());
        CollectionAssert.AreEqual(new[] { "{c" }, child.Errors.Select(error => error.Line).ToArray());
        Assert.AreEqual("explicit", root.Errors[2].Path);
        Assert.IsInstanceOfType<GlobSyntaxException>(child.Errors[0].Exception);
    }

    [TestMethod]
    public void Errors_ForUnreadableFiles_NameOnlyTheExplicitOnes()
    {
        FakeIgnoreFileSystem files = Repository()
            .Unreadable("/w/.ignore", new IOException())
            .Unreadable("/w/.gitignore", new UnauthorizedAccessException())
            .Unreadable("/w/locked", new IOException())
            .Directory("/w/directory");

        IgnoreDirectory directory = Open(files, new IgnoreOptions { ExplicitIgnoreFiles = ["missing", "directory", "locked"] });

        CollectionAssert.AreEqual(new[] { "missing", "directory", "locked" }, directory.Errors.Select(error => error.Path).ToArray());
        Assert.IsInstanceOfType<FileNotFoundException>(directory.Errors[0].Exception);
        Assert.IsInstanceOfType<UnauthorizedAccessException>(directory.Errors[1].Exception);
        Assert.IsInstanceOfType<IOException>(directory.Errors[2].Exception);
        Assert.IsNull(directory.Errors[0].LineNumber);
        Assert.IsNull(directory.Errors[0].Line);
    }

    [TestMethod]
    public void OpenRoot_WhenReadingFailsForAnotherReason_LetsTheExceptionOut() =>
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            Open(new FakeIgnoreFileSystem().Unreadable("/w/.ignore", new InvalidOperationException()), Everything));

    private static FakeIgnoreFileSystem Repository() => new FakeIgnoreFileSystem().Directory("/w/.git");

    private static IgnoreDirectory Open(FakeIgnoreFileSystem files, IgnoreOptions options, string searchRoot = ".") =>
        IgnoreDirectory.OpenRoot(options, files, "/w", searchRoot);
}
