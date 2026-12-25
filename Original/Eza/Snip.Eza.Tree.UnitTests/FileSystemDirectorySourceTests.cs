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
            if (new DirectoryInfo(link).LinkTarget is null)
            {
                continue;
            }

            // Off Windows, Directory.Delete refuses a link whose target is gone; on Windows, File.Delete refuses a directory link.
            if (OperatingSystem.IsWindows())
            {
                System.IO.Directory.Delete(link);
            }
            else
            {
                System.IO.File.Delete(link);
            }
        }

        System.IO.Directory.Delete(root, recursive: true);
    }

    private static EntryMetadata KindOnly(string path, EntryKind recordedKind) => new(recordedKind, 0);

    private static FileSystemDirectorySource Source() => new(KindOnly);

    private string R(params string[] parts) => Path.Join([root, "r", .. parts]);

    [TestMethod]
    public void ReadEntries_GivesEveryEntryWithItsKind()
    {
        IReadOnlyList<EzaEntry> entries = Source().ReadEntries(R());

        Assert.AreEqual("a.txt:File b:Directory f:Directory z.txt:File", string.Join(" ", entries.OrderBy(entry => entry.Name, StringComparer.Ordinal).Select(entry => $"{entry.Name}:{entry.Metadata.Kind}")));
        Assert.IsFalse(entries.Any(entry => entry.LinksToDirectory));
    }

    [TestMethod]
    [DataRow("a dir ")]
    [DataRow("a dir..")]
    [DataRow("a dir/.")]
    [DataRow("a dir.")]
    public void EnumeratedPath_OffWindows_IsThePathAsGiven(string path) =>
        Assert.AreEqual(path, FileSystemDirectorySource.EnumeratedPath(path, windows: false));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(@"C:\d", @"C:\d")]
    [DataRow(@"C:\d.", @"C:\d.")]
    [DataRow(@"C:\d\.", @"C:\d\.")]
    [DataRow("C:/.", "C:/.")]
    [DataRow(@"C:\d ", @"\\?\C:\d ")]
    [DataRow(@"C:\d..", @"\\?\C:\d..")]
    [DataRow(@"C:\d \.", @"\\?\C:\d ")]
    [DataRow(@"\\host\share\d ", @"\\?\UNC\host\share\d ")]
    public void EnumeratedPath_OnWindows_KeepsTheSpacesAndDotsWindowsWouldDrop(string path, string expected) =>
        Assert.AreEqual(expected, FileSystemDirectorySource.EnumeratedPath(path, windows: true));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ReadEntries_NameWithASpaceAfterItOnWindows_IsNotTheDirectoryWithoutIt() =>
        Assert.ThrowsExactly<DirectoryNotFoundException>(() => Source().ReadEntries(R("b") + " "));

    [TestMethod]
    [DataRow(false, "b B _ a")]
    [DataRow(true, "B _ a b")]
    public void InListingOrder_KeepsTheDirectorysOrderOffWindowsAndSortsByNameOnIt(bool windows, string expected)
    {
        (string Name, string Path, EntryKind Kind)[] entries = [.. "b B _ a".Split(' ').Select(name => (name, name, EntryKind.File))];

        Assert.AreEqual(expected, string.Join(' ', FileSystemDirectorySource.InListingOrder(entries, windows).Select(entry => entry.Name)));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void ReadEntries_OffWindows_KeepsTheDirectorysOrder()
    {
        string[] order = CreateFilesOfOneSize();

        CollectionAssert.AreEqual(order, Source().ReadEntries(R("f")).Select(entry => entry.Name).ToArray());
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ReadEntries_OnWindows_SortsByName()
    {
        string[] order = CreateFilesOfOneSize();
        Array.Sort(order, StringComparer.Ordinal);

        CollectionAssert.AreEqual(order, Source().ReadEntries(R("f")).Select(entry => entry.Name).ToArray());
    }

    // Returns the names in the order the directory gives them. There are enough that no file system is likely to give them by name.
    private string[] CreateFilesOfOneSize()
    {
        foreach (int number in Enumerable.Range(0, 40))
        {
            System.IO.File.WriteAllText(R("f", $"n{number * 7 % 40}"), "x");
        }

        return [.. System.IO.Directory.GetFiles(R("f")).Select(path => Path.GetFileName(path))];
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

        CollectionAssert.AreEquivalent(new[] { R("b", "c.txt"), R("b", "d") }, paths);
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
        // Measured: every component of an absolute argument uses up a level, the root one and a Windows drive or share one more.
        int components = OperatingSystem.IsWindows() ? 1 : 0;
        for (DirectoryInfo? directory = new(R()); directory is not null; directory = directory.Parent)
        {
            components++;
        }

        string lines = Walks.Recursion(Source(), Walks.Options(level: components + 2), argument: R());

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

    [TestMethod]
    public void ReadEntries_ALinkToADirectoryThatIsGone_DoesNotLinkToADirectory()
    {
        CreateLinkOrSkip(R("lb"), "gone");

        Assert.IsFalse(Source().ReadEntries(R()).Single(entry => entry.Name == "lb").LinksToDirectory);
    }

    // A target with .. in it after \\?\ is stored as it stands, and .NET leaves the .. there.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void IdentityOf_ALinkToAPathWithDotsAfterThePrefix_IsTheDirectorysOwnPath()
    {
        CreateLinkOrSkip(R("lb"), @"\\?\" + R("b", "..", "b"));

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
