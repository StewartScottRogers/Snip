namespace Snip.Eza.Git.Status;

[TestClass]
public sealed class GitSubmoduleVisitsTests
{
    [TestMethod]
    public void IsClean_AskedTwice_LooksOnce()
    {
        GitSubmoduleVisits visits = new();
        int looks = 0;
        bool Look()
        {
            looks++;
            return false;
        }

        Assert.IsFalse(visits.IsClean("g", "w", countsUntracked: true, Look));
        Assert.IsFalse(visits.IsClean("g", "w", countsUntracked: true, Look));
        Assert.AreEqual(1, looks);
    }

    [TestMethod]
    public void IsClean_SubmodulesThatLeadToEachOther_End()
    {
        GitSubmoduleVisits visits = new();

        Assert.IsTrue(visits.IsClean("a", "w", countsUntracked: true, () => visits.IsClean("b", "w", countsUntracked: true, () => visits.IsClean("a", "w", countsUntracked: true, () => false))));
    }

    [TestMethod]
    public void IsClean_NestedWithoutEnd_StopsAndCountsAsClean()
    {
        GitSubmoduleVisits visits = new();
        int depth = 0;
        bool Look() => visits.IsClean($"{++depth}", "w", countsUntracked: false, Look);

        Assert.IsTrue(Look());
        Assert.IsLessThan(100, depth);
    }
}
