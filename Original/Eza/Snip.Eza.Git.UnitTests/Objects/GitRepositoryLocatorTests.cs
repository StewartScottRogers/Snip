using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

[TestClass]
public sealed class GitRepositoryLocatorTests
{
    [TestMethod]
    public void Find_SubdirectoryOfRepository_ReturnsTheGitFolder()
    {
        using TemporaryGitRepository repository = new();
        string subdirectory = Path.Combine(repository.Root, "src", "deep");
        Directory.CreateDirectory(subdirectory);

        GitRepositoryLocation? location = GitRepositoryLocator.Find(subdirectory);

        Assert.IsNotNull(location);
        Assert.AreEqual(Path.GetFullPath(repository.Root), location.WorkTreeDirectory);
        Assert.AreEqual(Path.GetFullPath(repository.GitDirectory), location.GitDirectory);
        Assert.AreEqual(location.GitDirectory, location.CommonDirectory);
    }

    [TestMethod]
    public void Find_LinkedWorktreeGitFile_FollowsGitdirAndCommondir()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile(Path.Combine("worktrees", "linked", "commondir"), "../..\n");
        repository.WriteFile(Path.Combine("linked", ".git"), "gitdir: ../.git/worktrees/linked\n");

        GitRepositoryLocation? location = GitRepositoryLocator.Find(Path.Combine(repository.Root, "linked"));

        Assert.IsNotNull(location);
        Assert.AreEqual(Path.GetFullPath(Path.Combine(repository.Root, "linked")), location.WorkTreeDirectory);
        Assert.AreEqual(Path.GetFullPath(Path.Combine(repository.GitDirectory, "worktrees", "linked")), location.GitDirectory);
        Assert.AreEqual(Path.GetFullPath(repository.GitDirectory), location.CommonDirectory);
    }

    [TestMethod]
    public void Find_NoRepositoryUpToTheRoot_ReturnsNull()
    {
        string root = Path.Combine(Path.GetTempPath(), "snip-eza-git-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, ".git"), "not a gitdir line\n");

        try
        {
            GitRepositoryLocation? location = GitRepositoryLocator.Find(root);

            Assert.IsNull(location);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    [DataRow("gitdir: .git\n")]
    [DataRow("gitdir: ../a/.git\n")]
    [DataRow("gitdir:\n")]
    public void At_GitFileLeadingToItselfOrNowhere_GivesNoGitDirectory(string content)
    {
        using TemporaryGitRepository repository = new();
        repository.WriteFile("a/.git", content);

        GitRepositoryLocation? location = GitRepositoryLocator.At(Path.Combine(repository.Root, "a"));

        Assert.IsFalse(location is not null && Directory.Exists(location.GitDirectory));
    }

    [TestMethod]
    public void At_GitFileTooLongToBeOne_IsNull()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteFile("a/.git", "gitdir: ../.git" + new string(' ', 1 << 21));

        Assert.IsNull(GitRepositoryLocator.At(Path.Combine(repository.Root, "a")));
        Assert.AreEqual(Path.GetFullPath(repository.Root), GitRepositoryLocator.Find(Path.Combine(repository.Root, "a"))?.WorkTreeDirectory);
    }

    [TestMethod]
    [DataRow("\n")]
    [DataRow(".\n")]
    public void At_CommondirThatIsNone_LeadsToNothingWithObjects(string content)
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("commondir", content);

        GitRepositoryLocation? location = GitRepositoryLocator.At(repository.Root);

        Assert.IsNotNull(location);
        Assert.IsFalse(Directory.Exists(location.CommonDirectory));
    }

    [TestMethod]
    public void AsGitDirectory_FollowsItsCommondir()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("commondir", "../other\n");
        Assert.AreEqual(Path.GetFullPath(Path.Combine(repository.Root, "other")), GitRepositoryLocator.AsGitDirectory(repository.GitDirectory)?.CommonDirectory);

        repository.WriteGitFile("commondir", new string('x', 1 << 21));
        Assert.IsNull(GitRepositoryLocator.AsGitDirectory(repository.GitDirectory));
    }
}
