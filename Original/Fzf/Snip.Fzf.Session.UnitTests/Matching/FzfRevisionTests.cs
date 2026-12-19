namespace Snip.Fzf.Session.Matching;

[TestClass]
public sealed class FzfRevisionTests
{
    [TestMethod]
    public void NextMajor_AfterMinorChanges_StartsMinorAgainAndBreaksCompatibility()
    {
        FzfRevision revision = new FzfRevision(2, 0).NextMinor().NextMinor();

        FzfRevision reloaded = revision.NextMajor();

        Assert.AreEqual(new FzfRevision(2, 2), revision);
        Assert.AreEqual(new FzfRevision(3, 0), reloaded);
        Assert.IsTrue(revision.IsCompatibleWith(new FzfRevision(2, 0)));
        Assert.IsFalse(reloaded.IsCompatibleWith(revision));
    }
}
