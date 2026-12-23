using static Snip.Eza.Tree.UnitTests.FakeDirectorySource;

namespace Snip.Eza.Tree.UnitTests;

/// <summary>What the walks give for a directory whose source fails, as eza 0.23.5 goes on after one (ADR-0225).</summary>
[TestClass]
public sealed class UnreadableDirectoryWalkTests
{
    private static readonly UnauthorizedAccessException Denied = new();
    private static readonly IOException Broken = new("broken", 5);

    private static readonly FakeDirectorySource Source = new FakeDirectorySource()
        .WithDirectory("r", File("a.txt"), Directory("un"), Directory("z"))
        .WithDirectory(P("r", "z"), File("b.txt"), Directory("bad"))
        .WithFailure(P("r", "un"), Denied)
        .WithFailure(P("r", "z", "bad"), Broken);

    [TestMethod]
    public void Tree_HoldsTheFailureOnTheDirectorysOwnLineAndGoesOn()
    {
        IReadOnlyList<TreeLine> lines = new EzaTreeWalker(Source, Walks.Options()).Walk("r", Directory("r"));

        Assert.AreEqual("r\n├── a.txt\n├── un\n└── z\n    ├── b.txt\n    └── bad", Walks.Tree(lines));
        CollectionAssert.AreEqual(new Exception?[] { null, null, Denied, null, null, Broken }, lines.Select(line => line.ReadFailure).ToArray());
    }

    [TestMethod]
    public void Tree_WithADeniedDirectoryBelowTheLevel_DoesNotReadIt()
    {
        IReadOnlyList<TreeLine> lines = new EzaTreeWalker(Source, Walks.Options(level: 1)).Walk("r", Directory("r"));

        Assert.IsTrue(lines.All(line => line.ReadFailure is null));
    }

    [TestMethod]
    public void Recurse_HoldsTheFailureOnAnEmptySectionAndGoesOn()
    {
        IReadOnlyList<RecursionSection> sections = new EzaRecursionWalker(Source, Walks.Options()).Walk("r");

        CollectionAssert.AreEqual(new Exception?[] { null, Denied, null, Broken }, sections.Select(section => section.ReadFailure).ToArray());
        Assert.IsEmpty(sections[1].Entries);
        Assert.AreEqual($"a.txt\nun\nz\n\n{P("r", "z")}:\nb.txt\nbad", Walks.Recursion(Source, Walks.Options()));
    }

    [TestMethod]
    public void ListArgument_ReadsTheArgumentAlone()
    {
        EzaRecursionWalker walker = new(Source, Walks.Options());

        Assert.AreEqual("a.txt un z", string.Join(' ', walker.ListArgument("r").Entries.Select(entry => entry.Name)));
        Assert.AreSame(Denied, walker.ListArgument(P("r", "un")).ReadFailure);
    }
}
