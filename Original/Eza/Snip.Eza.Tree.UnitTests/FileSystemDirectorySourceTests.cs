using Snip.Eza.Metadata;
using Snip.Eza.Sorting;

namespace Snip.Eza.Tree.UnitTests;

/// <summary>Walks real temporary directories, laid out like the one eza 0.23.5 was measured on.</summary>
[TestClass]
public sealed class FileSystemDirectorySourceTests
{
    private string root = string.Empty;

    [TestInitialize]
    public void CreateDirectory()
    {
        root = Path.Join(Path.GetTempPath(), "snip-eza-tree-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(Path.Join(root, "r", "b", "d"));
        System.IO.Directory.CreateDirectory(Path.Join(root, "r", "f"));
        foreach (string file in new[] { "a.txt", "z.txt", Path.Join("b", "c.txt"), Path.Join("b", "d", "e.txt") })
        {
            System.IO.File.WriteAllText(Path.Join(root, "r", file), "x");
        }
    }

    [TestCleanup]
    public void DeleteDirectory()
    {
        foreach (string link in new[] { Path.Join(root, "r", "b", "up"), Path.Join(root, "r", "lb") })
        {
            if (System.IO.Directory.Exists(link) || new DirectoryInfo(link).LinkTarget is not null)
            {
                System.IO.Directory.Delete(link);
            }
        }

        System.IO.Directory.Delete(root, recursive: true);
    }

    private static EntryMetadata KindOnly(string path, EntryKind recordedKind) => new(recordedKind, 0);

    private static FileSystemDirectorySource Source() => new(KindOnly);

    private string R(params string[] parts) => Path.Join([root, "r", .. parts]);

    [TestMethod]
    public void ReadEntries_GivesEntriesInOrdinalNameOrderWithTheirKinds()
    {
        IReadOnlyList<EzaEntry> entries = Source().ReadEntries(R());

        Assert.AreEqual("a.txt:File b:Directory f:Directory z.txt:File", string.Join(" ", entries.Select(entry => $"{entry.Name}:{entry.Metadata.Kind}")));
        Assert.IsFalse(entries.Any(entry => entry.LinksToDirectory));
    }

    [TestMethod]
    [DataRow(FileAttributes.Normal, EntryKind.File)]
    [DataRow(FileAttributes.Directory, EntryKind.Directory)]
    [DataRow(FileAttributes.ReparsePoint, EntryKind.Symlink)]
    [DataRow(FileAttributes.ReparsePoint | FileAttributes.Directory, EntryKind.Symlink)]
    public void KindOf_Attributes_TellLinksDirectoriesAndFiles(FileAttributes attributes, EntryKind kind)
    {
        Assert.AreEqual(kind, FileSystemDirectorySource.KindOf(attributes));
    }

    [TestMethod]
    public void ReadEntries_GivesTheMetadataReaderEachFullPath()
    {
        List<string> paths = [];

        _ = new FileSystemDirectorySource((path, kind) =>
        {
            paths.Add(path);
            return new EntryMetadata(kind, 0);
        }).ReadEntries(R("b"));

        CollectionAssert.AreEqual(new[] { R("b", "c.txt"), R("b", "d") }, paths);
    }

    [TestMethod]
    public void Walks_OverADirectoryThatIsGone_HoldTheFailure()
    {
        RecursionSection section = new EzaRecursionWalker(Source(), Walks.Options()).Walk(R("gone")).Single();
        TreeLine line = new EzaTreeWalker(Source(), Walks.Options()).Walk(R("gone"), FakeDirectorySource.Directory("gone")).Single();

        Assert.IsInstanceOfType<DirectoryNotFoundException>(section.ReadFailure);
        Assert.IsInstanceOfType<DirectoryNotFoundException>(line.ReadFailure);
    }

    [TestMethod]
    public void IdentityOf_ADirectory_IsAFullPathUnderItsParentsIdentity()
    {
        FileSystemDirectorySource source = Source();

        Assert.IsTrue(Path.IsPathFullyQualified(source.IdentityOf(R("b"))));
        Assert.AreEqual(Path.Join(source.IdentityOf(R()), "b"), source.IdentityOf(R("b")));
    }

    [TestMethod]
    public void Tree_OverATemporaryDirectory_MatchesEza()
    {
        IReadOnlyList<TreeLine> lines = new EzaTreeWalker(Source(), Walks.Options()).Walk(R(), FakeDirectorySource.Directory("r"));

        Assert.AreEqual(
            "├── a.txt\n├── b\n│   ├── c.txt\n│   └── d\n│       └── e.txt\n├── f\n└── z.txt",
            string.Join("\n", lines.Skip(1).Select(line => line.Branches + line.Entry.Name)));
    }

    [TestMethod]
    public void Recurse_OverATemporaryDirectory_MatchesEza()
    {
        string lines = Walks.Recursion(Source(), Walks.Options(level: 3), argument: R());

        Assert.AreEqual($"a.txt\nb\nf\nz.txt\n\n{R("b")}:\nc.txt\nd\n\n{R("f")}:", lines);
    }

    [TestMethod]
    public void Walks_OverALinkLoop_FollowAsEzaDoes()
    {
        CreateLinkOrSkip(R("b", "up"), R());
        CreateLinkOrSkip(R("lb"), R("b"));
        FileSystemDirectorySource source = Source();

        Assert.IsTrue(source.ReadEntries(R()).Single(entry => entry.Name == "lb").LinksToDirectory);
        Assert.AreEqual(source.IdentityOf(R()), source.IdentityOf(R("lb", "up")));
        Assert.AreEqual(source.IdentityOf(R("b", "d")), source.IdentityOf(R("lb", "d")));
        Assert.AreEqual(
            "├── a.txt\n├── b\n│   ├── c.txt\n│   ├── d\n│   │   └── e.txt\n│   └── up\n├── f\n├── lb\n│   ├── c.txt\n"
            + "│   ├── d\n│   │   └── e.txt\n│   └── up\n└── z.txt",
            string.Join("\n", new EzaTreeWalker(source, Walks.Options(follow: true)).Walk(R(), FakeDirectorySource.Directory("r")).Skip(1).Select(line => line.Branches + line.Entry.Name)));
    }

    [TestMethod]
    public void IdentityOf_ARelativeLink_ResolvesFromTheLinksDirectory()
    {
        CreateLinkOrSkip(R("lb"), "b");

        Assert.AreEqual(Source().IdentityOf(R("b")), Source().IdentityOf(R("lb")));
    }

    private static void CreateLinkOrSkip(string path, string target)
    {
        try
        {
            System.IO.Directory.CreateSymbolicLink(path, target);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Assert.Inconclusive("This account cannot create symbolic links: " + exception.Message);
        }
    }

    [TestMethod]
    public void IdentityOf_LinksInALoop_Ends()
    {
        File.CreateSymbolicLink(R("loop1"), "loop2");
        File.CreateSymbolicLink(R("loop2"), "loop1");

        Assert.StartsWith("loop", Path.GetFileName(Source().IdentityOf(R("loop1"))));
    }
}
