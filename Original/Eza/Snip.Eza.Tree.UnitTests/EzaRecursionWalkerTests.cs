using Snip.Eza.Sorting;
using static Snip.Eza.Tree.UnitTests.FakeDirectorySource;

namespace Snip.Eza.Tree.UnitTests;

/// <summary>Pins eza 0.23.5's measured <c>-1 --recurse</c> output (names only, without links' targets).</summary>
[TestClass]
public sealed class EzaRecursionWalkerTests
{
    private static readonly FakeDirectorySource Plain = new FakeDirectorySource()
        .WithDirectory("r", File("z.txt"), Directory("f"), Directory("b"), File("a.txt"))
        .WithDirectory(P("r", "b"), Directory("d"), File("c.txt"))
        .WithDirectory(P("r", "b", "d"), File("e.txt"))
        .WithDirectory(P("r", "f"));

    private static string Heading(params string[] parts) => P(parts) + ":";

    [TestMethod]
    public void Recurse_ListsEachDirectoryDepthFirstUnderAHeadingAfterABlankLine()
    {
        Assert.AreEqual(
            $"a.txt\nb\nf\nz.txt\n\n{Heading("r", "b")}\nc.txt\nd\n\n{Heading("r", "b", "d")}\ne.txt\n\n{Heading("r", "f")}",
            Walks.Recursion(Plain, Walks.Options()));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Recurse_OnWindows_JoinsHeadingsWithABackslash()
    {
        Assert.AreEqual(
            "a.txt\nb\nf\nz.txt\n\nr\\b:\nc.txt\nd\n\nr\\b\\d:\ne.txt\n\nr\\f:",
            Walks.Recursion(Plain, Walks.Options()));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Recurse_OffWindows_JoinsHeadingsWithASlash()
    {
        Assert.AreEqual(
            "a.txt\nb\nf\nz.txt\n\nr/b:\nc.txt\nd\n\nr/b/d:\ne.txt\n\nr/f:",
            Walks.Recursion(Plain, Walks.Options()));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public void Recurse_WithLevelUpToTwo_ListsTheArgumentOnly(int level)
    {
        Assert.AreEqual("a.txt\nb\nf\nz.txt", Walks.Recursion(Plain, Walks.Options(level: level)));
    }

    [TestMethod]
    public void Recurse_WithLevelThree_ListsTheDirectoriesOfAOneComponentArgument()
    {
        Assert.AreEqual(
            $"a.txt\nb\nf\nz.txt\n\n{Heading("r", "b")}\nc.txt\nd\n\n{Heading("r", "f")}",
            Walks.Recursion(Plain, Walks.Options(level: 3)));
    }

    // The level is the lowest -L at which eza 0.23.5 lists a directory below the argument.
    [TestMethod]
    [DataRow(".", 2)]
    [DataRow("./", 2)]
    [DataRow("./.", 2)]
    [DataRow("deep1", 3)]
    [DataRow("deep1/", 3)]
    [DataRow("deep1/.", 3)]
    [DataRow("./deep1", 3)]
    [DataRow("..", 3)]
    [DataRow("deep1/deep2", 4)]
    [DataRow("deep1//deep2", 4)]
    [DataRow("deep1/./deep2", 4)]
    [DataRow("deep1/..", 4)]
    [DataRow("deep1/deep2/a", 5)]
    [DataRow("../fx/deep1", 5)]
    [DataRow("/", 3)]
    [DataRow("/w/fx", 5)]
    [DataRow("/w/fx/deep1", 6)]
    public void Recurse_WithLevel_CountsTheArgumentsOwnComponents(string argument, int level) => AssertFirstListsBelowAt(argument, level);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(@".\deep1", 3)]
    [DataRow(@"deep1\deep2/a", 5)]
    [DataRow(@"deep1\\deep2", 4)]
    [DataRow(@"\w\fx", 5)]
    [DataRow("C:", 3)]
    [DataRow("C:.", 3)]
    [DataRow("C:deep1", 4)]
    [DataRow(@"C:\", 4)]
    [DataRow(@"C:\w\fx", 6)]
    [DataRow("C:/w/fx", 6)]
    [DataRow(@"\\?\C:\w\fx", 6)]
    [DataRow(@"\\server\share", 4)]
    [DataRow(@"\\server\share\", 4)]
    [DataRow(@"\\server\share\w\fx", 6)]
    [DataRow("//server/share/w/fx", 6)]
    public void Recurse_WithLevelOnWindows_CountsADriveAShareAndTheRoot(string argument, int level) => AssertFirstListsBelowAt(argument, level);

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Recurse_WithLevelOffWindows_CountsANameWithABackslashOnce() => AssertFirstListsBelowAt(@"ba\ck", 3);

    [TestMethod]
    public void Recurse_OnlyDirectories_ListsEmptiedDirectoriesUnderTheirHeadings()
    {
        Assert.AreEqual(
            $"b\nf\n\n{Heading("r", "b")}\nd\n\n{Heading("r", "b", "d")}\n\n{Heading("r", "f")}",
            Walks.Recursion(Plain, Walks.Options(filter: new EzaFilterOptions { OnlyDirectories = true })));
    }

    [TestMethod]
    public void Recurse_OnlyFiles_WalksIntoTheDirectoriesItDoesNotName()
    {
        EzaFilterOptions onlyFiles = new() { OnlyFiles = true, EntersDirectories = true };

        Assert.AreEqual(
            $"a.txt\nlb\nlf\nz.txt\n\n{Heading("r", "b")}\nc.txt\nup\n\n{Heading("r", "b", "d")}\ne.txt\n\n{Heading("r", "f")}",
            Walks.Recursion(Measured(), Walks.Options(filter: onlyFiles)));
        Assert.AreEqual(
            $"a.txt\nlb\nlf\nz.txt\n\n{Heading("r", "b")}\nc.txt\nup\n\n{Heading("r", "f")}\n\n{Heading("r", "lb")}\nc.txt\nup",
            Walks.Recursion(Measured(), Walks.Options(level: 3, follow: true, filter: onlyFiles)));
    }

    [TestMethod]
    public void Recurse_OnlyFilesFollowingSymlinksWithNoLevel_StopsAtALinkBackIntoTheWalk()
    {
        Assert.AreEqual(
            $"a.txt\nlb\nlf\nz.txt\n\n{Heading("r", "b")}\nc.txt\nup\n\n{Heading("r", "b", "d")}\ne.txt\n\n{Heading("r", "f")}\n\n"
            + $"{Heading("r", "lb")}\nc.txt\nup\n\n{Heading("r", "lb", "d")}\ne.txt",
            Walks.Recursion(Measured(), Walks.Options(follow: true, filter: new EzaFilterOptions { OnlyFiles = true, EntersDirectories = true })));
    }

    [TestMethod]
    public void Recurse_OnlyFilesPastADirectoryThatCannotBeRead_ListsTheRest()
    {
        FakeDirectorySource source = Measured().WithFailure(P("r", "b"), new UnauthorizedAccessException());

        IReadOnlyList<RecursionSection> sections =
            new EzaRecursionWalker(source, Walks.Options(filter: new EzaFilterOptions { OnlyFiles = true, EntersDirectories = true })).Walk("r");

        Assert.AreEqual($"r|{P("r", "b")}|{P("r", "f")}", string.Join('|', sections.Select(section => section.DirectoryPath)));
        Assert.IsInstanceOfType<UnauthorizedAccessException>(sections[1].ReadFailure);
    }

    [TestMethod]
    public void Recurse_OfOneOfSeveralArguments_HeadsTheArgumentAsGiven()
    {
        Assert.AreEqual(
            $"r/b:\nc.txt\nd\n\n{P("r/b", "d")}:\ne.txt",
            Walks.Recursion(Plain, Walks.Options(), argument: "r/b", headsArgument: true));
    }

    [TestMethod]
    public void Recurse_AfterOtherOutput_PutsABlankLineBeforeTheArgumentsHeading()
    {
        Assert.AreEqual(
            $"\nr/b:\nc.txt\nd\n\n{P("r/b", "d")}:\ne.txt",
            Walks.Recursion(Plain, Walks.Options(), argument: "r/b", headsArgument: true, followsOutput: true));
    }

    [TestMethod]
    public void Recurse_OfAnEmptyDirectory_WritesNothing()
    {
        Assert.AreEqual(string.Empty, Walks.Recursion(Plain, Walks.Options(), argument: P("r", "f")));
    }

    [TestMethod]
    public void Recurse_WithoutFollowSymlinks_DoesNotWalkLinks()
    {
        Assert.AreEqual(
            $"a.txt\nb\nf\nlb\nlf\nz.txt\n\n{Heading("r", "b")}\nc.txt\nd\nup\n\n{Heading("r", "b", "d")}\ne.txt\n\n{Heading("r", "f")}",
            Walks.Recursion(Measured(), Walks.Options()));
    }

    [TestMethod]
    public void Recurse_OfALinkToADirectory_ListsItsTargetsDirectoriesUnderTheLinksPath()
    {
        Assert.AreEqual($"c.txt\nd\nup\n\n{P("r/lb", "d")}:\ne.txt", Walks.Recursion(Measured(), Walks.Options(), argument: "r/lb"));
    }

    [TestMethod]
    public void Recurse_WithFollowSymlinksAndALevel_FollowsALinkLoopDownToTheLevel()
    {
        const string root = "a.txt\nb\nf\nlb\nlf\nz.txt";
        Assert.AreEqual(
            $"{root}\n\n{Heading("r", "b")}\nc.txt\nd\nup\n\n{Heading("r", "b", "d")}\ne.txt\n\n{Heading("r", "b", "up")}\n{root}\n\n"
            + $"{Heading("r", "f")}\n\n{Heading("r", "lb")}\nc.txt\nd\nup\n\n{Heading("r", "lb", "d")}\ne.txt\n\n{Heading("r", "lb", "up")}\n{root}",
            Walks.Recursion(Measured(), Walks.Options(level: 4, follow: true)));
    }

    [TestMethod]
    public void Recurse_WithFollowSymlinksAndNoLevel_StopsAtALinkBackIntoTheWalk()
    {
        Assert.AreEqual(
            $"a.txt\nb\nf\nlb\nlf\nz.txt\n\n{Heading("r", "b")}\nc.txt\nd\nup\n\n{Heading("r", "b", "d")}\ne.txt\n\n{Heading("r", "f")}\n\n"
            + $"{Heading("r", "lb")}\nc.txt\nd\nup\n\n{Heading("r", "lb", "d")}\ne.txt",
            Walks.Recursion(Measured(), Walks.Options(follow: true)));
    }

    [TestMethod]
    public void Walk_GivesEachSectionsDepth()
    {
        IReadOnlyList<RecursionSection> sections = new EzaRecursionWalker(Plain, Walks.Options()).Walk("r");

        Assert.AreEqual("0 1 2 1", string.Join(" ", sections.Select(section => section.Depth)));
    }

    [TestMethod]
    public void Walk_ReversedTies_KeepEachListingsOrderAndReverseTheSections()
    {
        FakeDirectorySource source = new FakeDirectorySource()
            .WithDirectory("r", FakeDirectorySource.Directory("b"), FakeDirectorySource.Directory("a"))
            .WithDirectory(FakeDirectorySource.P("r", "a"), FakeDirectorySource.File("y"), FakeDirectorySource.File("x"))
            .WithDirectory(FakeDirectorySource.P("r", "b"));
        EzaWalkOptions options = Walks.Options() with { Sort = new EzaSortOptions { Field = SortField.None, Reverse = true }, ReversesTies = true };

        IReadOnlyList<RecursionSection> sections = new EzaRecursionWalker(source, options).Walk("r");

        Assert.AreEqual("b a|y x|", string.Join('|', sections.Select(section => string.Join(' ', section.Entries.Select(entry => entry.Name)))));
    }

    private static void AssertFirstListsBelowAt(string argument, int level)
    {
        Assert.AreEqual(1, SectionCount(argument, level - 1), "The argument alone is listed one level lower.");
        Assert.AreEqual(2, SectionCount(argument, level), "The first directory is listed.");
        Assert.AreEqual(3, SectionCount(argument, level + 1), "Each level more lists one directory deeper.");
    }

    private static int SectionCount(string argument, int level) =>
        new EzaRecursionWalker(new EndlessDirectorySource(), Walks.Options(level: level)).Walk(argument).Count;

    /// <summary>Every directory holds one directory, so a walk goes as deep as its level lets it.</summary>
    private sealed class EndlessDirectorySource : IEzaDirectorySource
    {
        public IReadOnlyList<EzaEntry> ReadEntries(string directoryPath) => [FakeDirectorySource.Directory("below")];

        public string IdentityOf(string directoryPath) => directoryPath;
    }
}
