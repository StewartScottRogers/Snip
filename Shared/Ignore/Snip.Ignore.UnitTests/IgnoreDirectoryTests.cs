using System.Text;

using Snip.Globset;

namespace Snip.Ignore;

/// <summary>Expected answers were measured on ripgrep 16.0.0 and fd 10.5.2, with <c>rg --files</c> and <c>fd</c>.</summary>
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
    public void OpenRoot_WithADirectoryPath_ReadsItsFilesThereAndThoseAboveIt()
    {
        FakeIgnoreFileSystem files = Repository().File("/w/other/.ignore", "own").File("/w/.ignore", "above").File("/w/s/.ignore", "named");
        string workingDirectory = Path.GetFullPath("/w");

        IgnoreDirectory directory = IgnoreDirectory.OpenRoot(new IgnoreOptions(), files, workingDirectory, "s", Path.Join(workingDirectory, "other"));

        Assert.AreEqual(IgnoreMatch.Ignored, directory.Match("own", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.Ignored, directory.Match("above", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.None, directory.Match("named", isDirectory: false));
    }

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
    [DataRow("/w/.gitignore", "/w/.gitignore")]
    [DataRow("/w/s/.ignore", "/w/s/.ignore")]
    [DataRow("/w/explicit", "explicit")]
    [DataRow("/home/ignore", "/home/ignore")]
    public void FindDecidingRule_NamesTheLineAndItsFile(string file, string shown)
    {
        IgnoreDirectory directory = Open(Repository().File(file, "a\n!*b\n"), Everything).OpenChild("s");

        IgnoreRule? ignoring = directory.FindDecidingRule("a", isDirectory: false);
        IgnoreRule? keeping = directory.FindDecidingRule("ab", isDirectory: false);

        Assert.IsNotNull(ignoring);
        Assert.IsNotNull(keeping);
        Assert.IsNull(directory.FindDecidingRule("c", isDirectory: false));
        StringAssert.EndsWith(ignoring.FilePath.Replace('\\', '/'), shown);
        StringAssert.EndsWith(keeping.FilePath.Replace('\\', '/'), shown);
        Assert.AreEqual(("a", false), (ignoring.Glob.Pattern, ignoring.IsWhitelist));
        Assert.AreEqual(("*b", true), (keeping.Glob.Pattern, keeping.IsWhitelist));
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
    public void Match_ForASearchRootInAnotherLetterCase_MatchesTheRulesAboveItWithItsRealName()
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/w/.ignore", "/sub/a\n/SUB/b\n/sub/in/c").Leads("/w/SUB", "/w/sub");

        IgnoreDirectory directory = Open(files, Everything, "SUB");

        Assert.AreEqual(IgnoreMatch.Ignored, directory.Match("a", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.None, directory.Match("b", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.Ignored, directory.OpenChild("in").Match("c", isDirectory: false));
        CollectionAssert.AreEqual(new[] { Path.GetFullPath("/w/SUB") }, files.Resolved, "asked once, for the root alone");
    }

    [TestMethod]
    public void Match_ForASearchRootThatIsALink_AppliesTheRulesAboveItsTarget()
    {
        FakeIgnoreFileSystem files = Repository().Directory("/o/.git").Leads("/w/link", "/o/target")
            .File("/w/.ignore", "a").File("/w/.gitignore", "a").File("/o/.gitignore", "/target/b\n/link/c").File("/w/link/.ignore", "/d").File("/w/explicit", "/link/e");

        IgnoreDirectory directory = Open(files, Everything, "link");

        string ignored = string.Concat("abcde".Where(name => directory.Match(name.ToString(), isDirectory: false) == IgnoreMatch.Ignored));
        Assert.AreEqual("bde", ignored);
    }

    [TestMethod]
    public void Match_ForASearchRootWithoutARealPath_AppliesNoRulesAboveIt()
    {
        FakeIgnoreFileSystem files = Repository().Leads("/w/s", null).File("/w/.ignore", "a\n{").File("/w/s/.ignore", "/b").File("/w/s/.gitignore", "c").File("/w/explicit", "/s/d");

        IgnoreDirectory directory = Open(files, Everything, "s");

        string ignored = string.Concat("abcd".Where(name => directory.Match(name.ToString(), isDirectory: false) == IgnoreMatch.Ignored));
        Assert.AreEqual("bd", ignored);
        Assert.IsEmpty(directory.Errors);
    }

    [TestMethod]
    [DataRow(false, null, 0)]
    [DataRow(false, "/home/ignore", 1)]
    [DataRow(true, null, 1)]
    public void OpenRoot_LooksForTheRealPathOnlyWhenARuleCouldComeFromAbove(bool usesDotIgnore, string? globalFile, int expected)
    {
        FakeIgnoreFileSystem files = new();

        Open(files, new IgnoreOptions { UseDotIgnore = usesDotIgnore, UseGitIgnore = false, UseGitExclude = false, GlobalGitIgnoreFile = globalFile, ExplicitIgnoreFiles = ["explicit"] });

        Assert.HasCount(expected, files.Resolved);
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
    [DataRow("././s", "/s/a", null, IgnoreMatch.Ignored)]
    [DataRow("./.", "/s/a", "s", IgnoreMatch.Ignored)]
    [DataRow("./s/./t", "/s/t/a", null, IgnoreMatch.None)]
    [DataRow("..", "/s/a", "w/s", IgnoreMatch.None)]
    [DataRow("/", "/s/a", "w/s", IgnoreMatch.Ignored)]
    [DataRow("s", "/s/a", null, IgnoreMatch.Ignored)]
    [DataRow("/w/s", "/s/a", null, IgnoreMatch.Ignored)]
    [DataRow("s/../s", "/s/a", null, IgnoreMatch.None)]
    [DataRow("../o", "/../o/a", null, IgnoreMatch.Ignored)]
    [DataRow("../o", "/o/a", null, IgnoreMatch.None)]
    [DataRow("../o", "a", null, IgnoreMatch.Ignored)]
    [DataRow("/o", "a", null, IgnoreMatch.Ignored)]
    public void Match_WithAnExplicitFile_AnchorsItToTheWorkingDirectory(string searchRoot, string pattern, string? child, IgnoreMatch expected)
    {
        // Windows compares drives, so give a full path the one the fake file system uses.
        string root = searchRoot.StartsWith('/') ? Path.GetFullPath(searchRoot) : searchRoot;
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/w/explicit", pattern);
        IgnoreDirectory directory = IgnoreDirectory.OpenRoot(Everything, files, Path.GetFullPath("/w"), root);
        foreach (string name in child?.Split('/') ?? [])
        {
            directory = directory.OpenChild(name);
        }

        Assert.AreEqual(expected, directory.Match("a", isDirectory: false));
    }

    [TestMethod]
    [DataRow(GlobRules.BeforeRipgrep16, "/*", IgnoreMatch.Ignored)]
    [DataRow(GlobRules.BeforeRipgrep16, "w", IgnoreMatch.None)]
    [DataRow(GlobRules.Ripgrep16, "/*", IgnoreMatch.None)]
    [DataRow(GlobRules.Ripgrep16, "w", IgnoreMatch.Ignored)]
    public void Match_ForTheWorkingDirectoryItself_SeesAnEmptyPathExceptForRipgrep16(GlobRules rules, string pattern, IgnoreMatch expected)
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/r/w/explicit", pattern);
        IgnoreDirectory directory = IgnoreDirectory.OpenRoot(Everything with { Rules = rules }, files, Path.GetFullPath("/r/w"), Path.GetFullPath("/r"));

        Assert.AreEqual(expected, directory.Match("w", isDirectory: true));
        Assert.AreEqual(IgnoreMatch.None, directory.Match("v", isDirectory: true));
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
    [DataRow("gitdir: /real/.git/worktrees/x\n", "", false, DisplayName = "Nor with an empty one")]
    [DataRow("gitdir: /real/.git/worktrees/x\n", "../real/.git\n", false, DisplayName = "A path that starts with a dot starts at the git directory")]
    [DataRow("gitdir: /real/.git/worktrees/x\n", "common\n", true, DisplayName = "Any other relative path starts at the working directory")]
    public void Match_InALinkedWorktree_AppliesTheMainRepositorysExclude(string dotGit, string? commonDirectory, bool isApplied)
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/w/.git", dotGit).File("/real/.git/info/exclude", "a").File("/w/common/info/exclude", "a").File("/w/.gitignore", "b");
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

        CollectionAssert.AreEqual(new[] { "{d", "{a", "{b" }, root.Errors.Select(error => error.Line).ToArray());
        CollectionAssert.AreEqual(new[] { "{c" }, child.Errors.Select(error => error.Line).ToArray());
        Assert.AreEqual("explicit", root.Errors[0].Path);
        Assert.IsInstanceOfType<GlobSyntaxException>(child.Errors[0].Exception);
    }

    [TestMethod]
    public void Errors_ForAGitFileOutsideARepository_AreReportedThoughItsRulesDoNotApply()
    {
        IgnoreDirectory directory = Open(new FakeIgnoreFileSystem().File("/w/.gitignore", "{a\nb"), new IgnoreOptions());

        Assert.AreEqual("{a", directory.Errors.Single().Line);
        Assert.AreEqual(IgnoreMatch.None, directory.Match("b", isDirectory: false));
    }

    [TestMethod]
    public void Errors_WithoutParentDirectories_StillIncludeTheirs()
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/w/.ignore", "{a");

        IgnoreDirectory directory = Open(files, new IgnoreOptions { UseParentDirectories = false }, "/w/s");

        Assert.AreEqual("{a", directory.Errors.Single().Line);
    }

    [TestMethod]
    [DataRow(".ignore", "\u00ff\n", 0, DisplayName = "Dropped when it is the only problem")]
    [DataRow(".ignore", "{a\n\u00ff\n", 2, DisplayName = "Reported beside another")]
    [DataRow("explicit", "\u00ff\n", 1, DisplayName = "Reported for an explicit file")]
    public void Errors_ForALineThatIsNotUtf8_DependOnTheFileAndItsOtherErrors(string file, string latin1Content, int expected)
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/w/explicit", "").File("/w/" + file, Encoding.Latin1.GetBytes(latin1Content));

        Assert.HasCount(expected, Open(files, Everything).Errors);
    }

    [TestMethod]
    [DataRow(".ignore")]
    [DataRow("explicit")]
    public void Match_WithRipgrep16Rules_ReachesEveryKindOfFile(string file)
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/w/explicit", "").File("/w/" + file, "*\n!\n");

        Assert.AreEqual(IgnoreMatch.Whitelisted, Open(files, Everything).Match("a", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.Ignored, Open(files, Everything with { Rules = GlobRules.Ripgrep16 }).Match("a", isDirectory: false));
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

    [TestMethod]
    [DataRow(".ignore")]
    [DataRow("explicit")]
    public void Match_WithBackslashBesideDoubleStarAsASeparator_ReadsTheLineInEveryKindOfFile(string name)
    {
        FakeIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/w/" + name, "**\\\n");
        IgnoreOptions options = new() { ExplicitIgnoreFiles = name == "explicit" ? [name] : [] };
        string workingDirectory = Path.GetFullPath("/w");

        IgnoreDirectory asByDefault = IgnoreDirectory.OpenRoot(options, files, workingDirectory, ".");
        IgnoreDirectory asOnWindows = IgnoreDirectory.OpenRoot(options with { BackslashIsSeparatorBesideDoubleStar = true }, files, workingDirectory, ".");

        Assert.AreEqual(IgnoreMatch.None, asByDefault.Match("a", isDirectory: false));
        Assert.HasCount(1, asByDefault.Errors);
        Assert.AreEqual(IgnoreMatch.Ignored, asOnWindows.Match("a", isDirectory: false));
        Assert.IsEmpty(asOnWindows.Errors);
    }
}
