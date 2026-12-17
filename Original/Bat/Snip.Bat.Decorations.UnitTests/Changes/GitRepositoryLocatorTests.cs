using System.Text;
using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Pins how GitRepositoryLocator finds a repository from a directory.</summary>
[TestClass]
public sealed class GitRepositoryLocatorTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "snip-locator"));

    [TestMethod]
    public void Find_DirectoryWithDotGitDirectory_IsThatRepository()
    {
        FakeGitRepositoryFiles files = new();
        string gitDirectory = Path.Combine(Root, ".git");
        files.Add(Path.Combine(gitDirectory, "HEAD"), []);

        GitRepositoryLocation? location = GitRepositoryLocator.Find(Path.Combine(Root, "a", "b"), files);

        Assert.AreEqual(new GitRepositoryLocation(Root, gitDirectory, gitDirectory), location);
    }

    [TestMethod]
    public void Find_LinkedWorktree_ReadsGitDirectoryAndCommonDirectory()
    {
        FakeGitRepositoryFiles files = new();
        string worktree = Path.Combine(Root, "lane");
        string main = Path.Combine(Root, "main", ".git");
        string linked = Path.Combine(main, "worktrees", "lane");
        files.Add(Path.Combine(worktree, ".git"), Encoding.UTF8.GetBytes("gitdir: ../main/.git/worktrees/lane\n"));
        files.Add(Path.Combine(linked, "HEAD"), []);
        files.Add(Path.Combine(linked, "commondir"), Encoding.UTF8.GetBytes("../..\n"));

        GitRepositoryLocation? location = GitRepositoryLocator.Find(worktree, files);

        Assert.AreEqual(new GitRepositoryLocation(worktree, linked, main), location);
    }

    [TestMethod]
    public void Find_DotGitFileWithoutGitDirectoryLine_KeepsLookingUpwards()
    {
        FakeGitRepositoryFiles files = new();
        files.Add(Path.Combine(Root, "inner", ".git"), Encoding.UTF8.GetBytes("nonsense\n"));
        files.Add(Path.Combine(Root, ".git", "HEAD"), []);

        Assert.AreEqual(Root, GitRepositoryLocator.Find(Path.Combine(Root, "inner"), files)?.WorkTree);
    }

    [TestMethod]
    public void Find_DotGitDirectoryWithoutHead_IsNoRepository()
    {
        FakeGitRepositoryFiles files = new();
        files.AddDirectory(Path.Combine(Root, ".git"));

        Assert.IsNull(GitRepositoryLocator.Find(Root, files));
    }

    [TestMethod]
    public void Find_NullFiles_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GitRepositoryLocator.Find(Root, null!));
    }
}
