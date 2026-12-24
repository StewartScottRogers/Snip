using Snip.Eza.Metadata.Reading;
using Snip.Eza.Tree;

namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaRealPathsTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Of_PathWithLinks_IsWhereTheyLead(bool windows)
    {
        using EzaFixture fixture = new();
        string root = Root(fixture);
        Directory.CreateSymbolicLink(Path.Join(root, "relative"), Path.Join("src", "sub"));
        Directory.CreateSymbolicLink(Path.Join(root, "full"), Path.Join(root, "relative"));
        EzaRealPaths paths = new(windows);

        Assert.AreEqual(new EzaRealPath(Path.Join(root, "src", "sub"), EndsInLink: true, IsBroken: false), paths.Of(Path.Join(root, "full")));
        Assert.AreEqual(new EzaRealPath(Path.Join(root, "src", "sub", "lib.rs"), EndsInLink: false, IsBroken: false), paths.Of(Path.Join(root, "full", "lib.rs")));
        Assert.AreEqual(new EzaRealPath(Path.Join(root, "gone"), EndsInLink: false, IsBroken: false), paths.Of(Path.Join(root, "gone")));
        string missing = Path.Join(root, "gone", windows ? "y" : "...");
        Assert.AreEqual(missing, paths.Of(missing).Path, "three dots are a name but to Windows");
        Assert.AreEqual(Path.GetPathRoot(root), paths.Of(Path.GetPathRoot(root)!).Path);
    }

    [TestMethod]
    public void Of_ParentOfALink_IsTheTargetsParentExceptByWindowsRules()
    {
        using EzaFixture fixture = new();
        string root = Root(fixture);
        Directory.CreateSymbolicLink(Path.Join(root, "link"), Path.Join("src", "sub"));

        Assert.AreEqual(Path.Join(root, "src"), new EzaRealPaths(windows: false).Of(Path.Join(root, "link") + "/..").Path);
        Assert.AreEqual(Path.Join(root, "src", "sub"), new EzaRealPaths(windows: false).Of(Path.Join(root, "link") + "/.").Path);
        Assert.AreEqual(root, new EzaRealPaths(windows: true).Of(Path.Join(root, "link") + "/..").Path);
        Assert.AreEqual(Path.GetPathRoot(root), new EzaRealPaths(windows: false).Of(Path.GetPathRoot(root) + "..").Path);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Of_LinkThatLeadsNowhereOrInALoop_IsBrokenAndKeepsThePathGiven(bool windows)
    {
        using EzaFixture fixture = new();
        string root = Root(fixture);
        File.CreateSymbolicLink(Path.Join(root, "nowhere"), "gone");
        File.CreateSymbolicLink(Path.Join(root, "loop"), "loop");
        EzaRealPaths paths = new(windows);

        foreach (string name in new[] { "nowhere", "loop" })
        {
            Assert.AreEqual(new EzaRealPath(Path.Join(root, name), EndsInLink: false, IsBroken: true), paths.Of(Path.Join(root, name)));
            Assert.IsTrue(paths.Of(Path.Join(root, name, "below")).IsBroken);
        }
    }

    // The host does not exist, so a try to reach it would take seconds.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Of_LinkToANetworkShare_IsNotFollowed()
    {
        using EzaFixture fixture = new();
        string link = Path.Join(Root(fixture), "share");
        File.CreateSymbolicLink(link, @"\\host.invalid\share\x");

        Assert.IsTrue(new EzaRealPaths(windows: true).Of(link).IsBroken);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Of_WindowsRules_GiveNamesTheCaseTheyHaveOnDisk()
    {
        using EzaFixture fixture = new();
        string root = Root(fixture);

        Assert.AreEqual(Path.Join(root, "src", "main.rs"), new EzaRealPaths(windows: true).Of(Path.Join(root, "SRC", "Main.RS")).Path);
        Assert.AreEqual(Path.Join(root, "SRC", "Main.RS"), new EzaRealPaths(windows: false).Of(Path.Join(root, "SRC", "Main.RS")).Path);
    }

    private static string Root(EzaFixture fixture) => new FileSystemDirectorySource((path, _) => new SystemEntryMetadataReader().Read(path)).IdentityOf(fixture.Root);
}
