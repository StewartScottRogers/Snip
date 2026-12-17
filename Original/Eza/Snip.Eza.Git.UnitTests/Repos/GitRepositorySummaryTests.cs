using Snip.Eza.Git.Repos;

namespace Snip.Eza.Git.UnitTests.Repos;

[TestClass]
public sealed class GitRepositorySummaryTests
{
    [TestMethod]
    public void NotRepository_PrintsDashes()
    {
        Assert.AreEqual("-", GitRepositorySummary.NotRepository.StateText);
        Assert.AreEqual("-", GitRepositorySummary.NotRepository.BranchText);
        Assert.AreEqual(GitRepositoryBranchKind.None, GitRepositorySummary.NotRepository.BranchKind);
    }

    [TestMethod]
    [DataRow(GitRepositoryState.Clean, "|")]
    [DataRow(GitRepositoryState.Changed, "+")]
    [DataRow(GitRepositoryState.NotRepository, "-")]
    public void StateText_EachState_IsTheCharacterEzaPrints(GitRepositoryState state, string text) =>
        Assert.AreEqual(text, new GitRepositorySummary(state, GitRepositoryBranchKind.None, null).StateText);

    [TestMethod]
    [DataRow(GitRepositoryBranchKind.MainOrMaster, "main", "main")]
    [DataRow(GitRepositoryBranchKind.Other, "topic", "topic")]
    [DataRow(GitRepositoryBranchKind.Detached, null, "HEAD")]
    [DataRow(GitRepositoryBranchKind.None, null, "-")]
    public void BranchText_EachKind_IsTheTextEzaPrints(GitRepositoryBranchKind kind, string? name, string text) =>
        Assert.AreEqual(text, new GitRepositorySummary(GitRepositoryState.Clean, kind, name).BranchText);
}
