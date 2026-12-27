namespace Snip.Ripgrep.Selecting;

[TestClass]
public sealed class SearchRootTests
{
    [TestMethod]
    public void Of_PathWithoutAParentComponent_IsWalkedAsShown()
    {
        SearchRoot root = SearchRoot.Of("a/b", "/w", isWindows: false, _ => null);

        Assert.AreEqual(new SearchRoot("a/b", "a/b"), root);
        Assert.IsFalse(root.IsRerouted);
        Assert.AreEqual("a/b/c", root.Show("a/b/c"));
    }

    [TestMethod]
    public void Of_PathWithAParentComponent_ShowsWhatTheWalkFindsBelowThePathAsGiven()
    {
        SearchRoot root = SearchRoot.Of("l/..", "/w", isWindows: false, _ => "/real");

        Assert.IsTrue(root.IsRerouted);
        Assert.AreEqual("/real", root.Walked);
        Assert.AreEqual("l/..", root.Show("/real"));
        Assert.AreEqual(Path.Join("l/..", "c"), root.Show("/real/c"));
    }

    [TestMethod]
    public void Of_PathTheSystemReachesNothingBy_HasNothingToWalk() =>
        Assert.IsNull(SearchRoot.Of("missing/..", "/w", isWindows: false, _ => null).Walked);
}
