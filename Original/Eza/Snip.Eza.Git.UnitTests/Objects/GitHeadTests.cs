using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

[TestClass]
public sealed class GitHeadTests
{
    [TestMethod]
    public void IsDetachedAndIsUnborn_BranchWithCommit_AreFalse()
    {
        GitHead head = new("main", "0123");

        Assert.IsFalse(head.IsDetached);
        Assert.IsFalse(head.IsUnborn);
    }

    [TestMethod]
    public void IsDetachedAndIsUnborn_NeitherBranchNorCommit_AreTrue()
    {
        GitHead head = new(null, null);

        Assert.IsTrue(head.IsDetached);
        Assert.IsTrue(head.IsUnborn);
    }
}
