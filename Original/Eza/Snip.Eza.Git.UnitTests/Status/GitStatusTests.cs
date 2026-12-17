using Snip.Eza.Git.Status;

namespace Snip.Eza.Git.UnitTests.Status;

[TestClass]
public sealed class GitStatusTests
{
    [TestMethod]
    [DataRow(GitStatusCode.Unmodified, '-')]
    [DataRow(GitStatusCode.Conflicted, 'U')]
    [DataRow(GitStatusCode.TypeChange, 'T')]
    [DataRow(GitStatusCode.Deleted, 'D')]
    [DataRow(GitStatusCode.Modified, 'M')]
    [DataRow(GitStatusCode.New, 'N')]
    [DataRow(GitStatusCode.Ignored, 'I')]
    public void Letter_EachCode_IsTheCharacterEzaPrints(GitStatusCode code, char letter) =>
        Assert.AreEqual(letter, GitStatus.Letter(code));

    [TestMethod]
    public void Text_StagedThenUnstaged() =>
        Assert.AreEqual("NM", new GitStatus(GitStatusCode.New, GitStatusCode.Modified).Text);

    [TestMethod]
    public void Unmodified_IsTwoDashes() => Assert.AreEqual("--", GitStatus.Unmodified.Text);

    [TestMethod]
    [DataRow(GitStatusCode.New, GitStatusCode.Modified, GitStatusCode.New)]
    [DataRow(GitStatusCode.Deleted, GitStatusCode.Modified, GitStatusCode.Modified)]
    [DataRow(GitStatusCode.TypeChange, GitStatusCode.Deleted, GitStatusCode.Deleted)]
    [DataRow(GitStatusCode.Conflicted, GitStatusCode.TypeChange, GitStatusCode.TypeChange)]
    [DataRow(GitStatusCode.Unmodified, GitStatusCode.Conflicted, GitStatusCode.Conflicted)]
    [DataRow(GitStatusCode.Ignored, GitStatusCode.Unmodified, GitStatusCode.Unmodified)]
    [DataRow(GitStatusCode.Conflicted, GitStatusCode.Ignored, GitStatusCode.Conflicted)]
    public void Combine_EachColumn_TakesTheHigherRankAndDropsIgnored(GitStatusCode first, GitStatusCode second, GitStatusCode combined)
    {
        GitStatus result = new GitStatus(first, first).Combine(new GitStatus(second, second));

        Assert.AreEqual(new GitStatus(combined, combined), result);
    }

    [TestMethod]
    public void Combine_ColumnsAreIndependent() =>
        Assert.AreEqual(
            new GitStatus(GitStatusCode.Modified, GitStatusCode.New),
            new GitStatus(GitStatusCode.Modified, GitStatusCode.Unmodified).Combine(new GitStatus(GitStatusCode.Deleted, GitStatusCode.New)));
}
