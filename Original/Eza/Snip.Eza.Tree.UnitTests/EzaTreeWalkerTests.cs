using Snip.Eza.Sorting;
using static Snip.Eza.Tree.UnitTests.FakeDirectorySource;

namespace Snip.Eza.Tree.UnitTests;

/// <summary>Pins eza 0.23.5's measured <c>--tree</c> output (names only, without links' targets).</summary>
[TestClass]
public sealed class EzaTreeWalkerTests
{
    private static readonly FakeDirectorySource Plain = new FakeDirectorySource()
        .WithDirectory("r", File("z.txt"), Directory("f"), Directory("b"), File("a.txt"), Directory(".h"))
        .WithDirectory(P("r", "b"), Directory("d"), File("c.txt"))
        .WithDirectory(P("r", "b", "d"), File("e.txt"))
        .WithDirectory(P("r", ".h"), File("i.txt"))
        .WithDirectory(P("r", "f"));

    [TestMethod]
    public void Tree_DrawsBranchesAndFourColumnIndentsBelowTheRootLine()
    {
        Assert.AreEqual(
            "r\n├── a.txt\n├── b\n│   ├── c.txt\n│   └── d\n│       └── e.txt\n├── f\n└── z.txt",
            Walks.Tree(Plain, Walks.Options()));
    }

    [TestMethod]
    public void TreeAndRecursion_NameThatIsNotUtf8_IsEnteredByItsBytes()
    {
        FakeDirectorySource source = new FakeDirectorySource()
            .WithDirectory("r", Directory("d\uFFFD") with { NameInDirectory = "d\uDCFF" })
            .WithDirectory(P("r", "d\uDCFF"), File("in"));

        Assert.AreEqual("r\n└── d\uFFFD\n    └── in", Walks.Tree(source, Walks.Options()));
        Assert.AreEqual(P("r", "d\uDCFF"), new EzaRecursionWalker(source, Walks.Options()).Walk("r").Last().DirectoryPath);
    }

    [TestMethod]
    public void Tree_WithLevelOne_ShowsTheArgumentsEntriesOnly()
    {
        Assert.AreEqual("r\n├── a.txt\n├── b\n├── f\n└── z.txt", Walks.Tree(Plain, Walks.Options(level: 1)));
    }

    [TestMethod]
    public void Tree_WithLevelTwo_ShowsTwoLevels()
    {
        Assert.AreEqual("r\n├── a.txt\n├── b\n│   ├── c.txt\n│   └── d\n├── f\n└── z.txt", Walks.Tree(Plain, Walks.Options(level: 2)));
    }

    [TestMethod]
    public void Tree_WithLevelZero_ShowsTheRootLineOnly()
    {
        Assert.AreEqual("r", Walks.Tree(Plain, Walks.Options(level: 0)));
    }

    [TestMethod]
    public void Tree_Reversed_ReversesEveryLevel()
    {
        Assert.AreEqual(
            "r\n├── z.txt\n├── f\n├── b\n│   ├── d\n│   │   └── e.txt\n│   └── c.txt\n└── a.txt",
            Walks.Tree(Plain, Walks.Options(reverse: true)));
    }

    [TestMethod]
    public void Tree_WithAll_ShowsAndWalksHiddenDirectories()
    {
        Assert.AreEqual(
            "r\n├── .h\n│   └── i.txt\n├── a.txt\n├── b\n│   ├── c.txt\n│   └── d\n│       └── e.txt\n├── f\n└── z.txt",
            Walks.Tree(Plain, Walks.Options(filter: new EzaFilterOptions { DotFiles = DotFileVisibility.Show })));
    }

    [TestMethod]
    public void Tree_OnlyDirectories_FiltersEveryLevel()
    {
        Assert.AreEqual("r\n├── b\n│   └── d\n└── f", Walks.Tree(Plain, Walks.Options(filter: new EzaFilterOptions { OnlyDirectories = true })));
    }

    [TestMethod]
    public void Tree_OfAFile_IsItsOwnLineOnly()
    {
        IReadOnlyList<TreeLine> lines = new EzaTreeWalker(Plain, Walks.Options()).Walk(P("r", "a.txt"), File("a.txt"));

        Assert.AreEqual(P("r", "a.txt"), Walks.Tree(lines));
    }

    [TestMethod]
    public void Tree_JoinsEachEntrysPathOntoTheArgumentAsGiven()
    {
        IReadOnlyList<TreeLine> lines = new EzaTreeWalker(Plain, Walks.Options()).Walk("r", Directory("r"));

        Assert.AreEqual(P("r", "b", "d", "e.txt"), lines.Single(line => line.Entry.Name == "e.txt").Path);
        Assert.AreEqual(3, lines.Single(line => line.Entry.Name == "e.txt").Depth);
    }

    [TestMethod]
    public void Tree_WithoutFollowSymlinks_DoesNotWalkLinks()
    {
        Assert.AreEqual(
            "r\n├── a.txt\n├── b\n│   ├── c.txt\n│   ├── d\n│   │   └── e.txt\n│   └── up\n├── f\n├── lb\n├── lf\n└── z.txt",
            Walks.Tree(Measured(), Walks.Options()));
    }

    [TestMethod]
    public void Tree_OfALinkToADirectory_WithoutFollowSymlinks_IsItsOwnLineOnly()
    {
        IReadOnlyList<TreeLine> lines = new EzaTreeWalker(Measured(), Walks.Options()).Walk(P("r", "lb"), Link("lb", toDirectory: true));

        Assert.HasCount(1, lines);
    }

    [TestMethod]
    public void Tree_WithFollowSymlinksAndALevel_FollowsALinkLoopDownToTheLevel()
    {
        Assert.AreEqual(
            "r\n├── a.txt\n├── b\n│   ├── c.txt\n│   ├── d\n│   │   └── e.txt\n│   └── up\n│       ├── a.txt\n│       ├── b\n"
            + "│       ├── f\n│       ├── lb\n│       ├── lf\n│       └── z.txt\n├── f\n├── lb\n│   ├── c.txt\n│   ├── d\n│   │   └── e.txt\n"
            + "│   └── up\n│       ├── a.txt\n│       ├── b\n│       ├── f\n│       ├── lb\n│       ├── lf\n│       └── z.txt\n├── lf\n└── z.txt",
            Walks.Tree(Measured(), Walks.Options(level: 3, follow: true)));
    }

    [TestMethod]
    public void Tree_WithFollowSymlinksAndNoLevel_StopsAtALinkBackIntoTheWalk()
    {
        Assert.AreEqual(
            "r\n├── a.txt\n├── b\n│   ├── c.txt\n│   ├── d\n│   │   └── e.txt\n│   └── up\n├── f\n├── lb\n│   ├── c.txt\n"
            + "│   ├── d\n│   │   └── e.txt\n│   └── up\n├── lf\n└── z.txt",
            Walks.Tree(Measured(), Walks.Options(follow: true)));
    }

    [TestMethod]
    public void Tree_OfALinkToADirectory_WithFollowSymlinks_WalksItsTarget()
    {
        IReadOnlyList<TreeLine> lines = new EzaTreeWalker(Measured(), Walks.Options(follow: true)).Walk(P("r", "lb"), Link("lb", toDirectory: true));

        Assert.AreEqual("lb c.txt d e.txt up a.txt b f lb lf z.txt", string.Join(" ", lines.Select(line => line.Entry.Name)));
    }

    [TestMethod]
    [DataRow(false, false, "b a d c")]
    [DataRow(false, true, "b a d c")]
    [DataRow(true, false, "b a d c")]
    [DataRow(true, true, "c d a b")]
    public void Walk_EntriesThatSortAlike_AreReversedOnlyWhenBothOptionsAskForIt(bool reverse, bool reversesTies, string expected)
    {
        FakeDirectorySource source = new FakeDirectorySource().WithDirectory("r", [.. "b a d c".Split(' ').Select(FakeDirectorySource.File)]);
        EzaWalkOptions options = Walks.Options() with { Sort = new EzaSortOptions { Field = SortField.None, Reverse = reverse }, ReversesTies = reversesTies };

        IReadOnlyList<TreeLine> lines = new EzaTreeWalker(source, options).Walk("r", FakeDirectorySource.Directory("r"));

        Assert.AreEqual(expected, string.Join(' ', lines.Skip(1).Select(line => line.Entry.Name)));
    }
}
