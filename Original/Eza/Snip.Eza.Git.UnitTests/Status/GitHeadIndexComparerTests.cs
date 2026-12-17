using Snip.Eza.Git.Status;

namespace Snip.Eza.Git.UnitTests.Status;

[TestClass]
public sealed class GitHeadIndexComparerTests
{
    [TestMethod]
    public void Compare_NeitherSideHasThePath_IsUnmodified() =>
        Assert.AreEqual(GitStatusCode.Unmodified, GitHeadIndexComparer.Compare(null, null));
}
