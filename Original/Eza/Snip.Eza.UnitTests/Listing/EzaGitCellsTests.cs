using Snip.Eza.Git.Repos;
using Snip.Eza.Git.Status;
using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Grid;

namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaGitCellsTests
{
    private const string E = "\u001b";

    // T and U were measured for ADR-0059; the rest again here.
    [TestMethod]
    [DataRow(GitStatusCode.New, GitStatusCode.Modified, E + "[32mN" + E + "[34mM" + E + "[0m")]
    [DataRow(GitStatusCode.Deleted, GitStatusCode.New, E + "[31mD" + E + "[32mN" + E + "[0m")]
    [DataRow(GitStatusCode.New, GitStatusCode.New, E + "[32mNN" + E + "[0m")]
    [DataRow(GitStatusCode.TypeChange, GitStatusCode.Unmodified, E + "[35mT" + E + "[1;90m-" + E + "[0m")]
    [DataRow(GitStatusCode.Unmodified, GitStatusCode.Conflicted, E + "[1;90m-" + E + "[0m" + E + "[31mU" + E + "[0m")]
    [DataRow(GitStatusCode.Unmodified, GitStatusCode.Ignored, E + "[1;90m-" + E + "[0m" + E + "[2mI" + E + "[0m")]
    public void Status_DefaultColours_RunsTheLettersStylesTogether(GitStatusCode staged, GitStatusCode unstaged, string expected)
    {
        GridCell cell = new EzaGitCells(ColourScheme.Create(null, null, null)).Status(new GitStatus(staged, unstaged));

        Assert.AreEqual(new GridCell(expected, 2), cell);
    }

    [TestMethod]
    [DataRow("ga=38;5;1", "-" + E + "[38;5;1mN" + E + "[0m")]
    [DataRow("ga=0", "-N")]
    public void Status_KeySetByAVariable_ReplacesTheDefault(string variable, string expected)
    {
        GridCell cell = new EzaGitCells(ColourScheme.Create(null, "xx=0:" + variable, null)).Status(new GitStatus(GitStatusCode.Unmodified, GitStatusCode.New));

        Assert.AreEqual(expected, cell.Text);
    }

    [TestMethod]
    public void WithoutColours_CellsArePlain()
    {
        EzaGitCells cells = new(null);
        GitRepositorySummary summary = new(GitRepositoryState.Changed, GitRepositoryBranchKind.Other, "日本");

        Assert.AreEqual(new GridCell("N-", 2), cells.Status(new GitStatus(GitStatusCode.New, GitStatusCode.Unmodified)));
        Assert.AreEqual(new GridCell("+ 日本", 6), cells.StateAndBranch(summary));
        Assert.AreEqual(new GridCell("日本", 4), cells.Branch(summary));
    }
}
