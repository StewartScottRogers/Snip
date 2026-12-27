using Snip.Fd.Options;

namespace Snip.Fd;

/// <summary>What is walked, and what is shown, for a search path with <c>..</c> in it (measured on fd 10.5.2, ADR-0489).</summary>
[TestClass]
public sealed class FdWalkedRootTests
{
    [TestMethod]
    [DataRow("labs/..")]
    [DataRow("./labs/../")]
    [DataRow("../x")]
    public void Of_RootWithParentOffWindows_WalksTheRealPath(string root)
    {
        FdWalkedRoot walked = FdWalkedRoot.Of(root, "/work", isWindows: false, path => "/real");

        Assert.AreEqual(new FdWalkedRoot(root, "/real"), walked);
    }

    [TestMethod]
    [DataRow("dir", false)]
    [DataRow("dir..", false)]
    [DataRow("labs/..", true)]
    public void Of_RootTheSystemAndDotNetReadAlike_WalksTheRootItself(string root, bool isWindows)
    {
        FdWalkedRoot walked = FdWalkedRoot.Of(root, "/work", isWindows, path => "/real");

        Assert.AreEqual(new FdWalkedRoot(root, root), walked);
    }

    [TestMethod]
    public void Of_RootWithNoRealPath_WalksTheRootItself()
    {
        FdWalkedRoot walked = FdWalkedRoot.Of("labs/..", "/work", isWindows: false, path => null);

        Assert.AreEqual(new FdWalkedRoot("labs/..", "labs/.."), walked);
    }

    [TestMethod]
    [DataRow("/real", "labs/..", "")]
    [DataRow("/real/sub", "labs/..", "sub")]
    [DataRow("/real/sub/leaf.rs", "labs/..", "sub/leaf.rs")]
    public void Show_PathBelowAnotherRoot_PutsItBelowTheShownRoot(string path, string shown, string below)
    {
        FdWalkedRoot root = new(shown, "/real");

        Assert.AreEqual(Path.Join(shown, below), root.Show(path));
    }

    [TestMethod]
    public void Show_RootWalkedAsShown_KeepsThePath() => Assert.AreEqual("dir/a", new FdWalkedRoot("dir", "dir").Show("dir/a"));
}
