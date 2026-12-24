using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

/// <summary>Which repositories have a column in eza 0.23.5 -l --git, as measured.</summary>
[TestClass]
public sealed class GitRepositoryFormatTests
{
    [TestMethod]
    [DataRow("", true)]
    [DataRow("[core]\nrepositoryformatversion = 0\n[extensions]\nmystery = 1\n", true)]
    [DataRow("[core]\nrepositoryformatversion = 1\n[extensions]\nnoop = 1\nworktreeConfig = true\nobjectformat = sha1\n", true)]
    [DataRow("[core]\nrepositoryformatversion = 1\n[extensions]\npartialclone = origin\n", false)]
    [DataRow("[core]\nrepositoryformatversion = 1\n[extensions]\nrefstorage = reftable\n", false)]
    [DataRow("[core]\nrepositoryformatversion = 1\n[extensions]\nobjectformat = sha256\n", false)]
    [DataRow("[core]\nrepositoryformatversion = 1\n", true)]
    [DataRow("[core]\nrepositoryformatversion = 2\n", false)]
    [DataRow("[core]\nrepositoryformatversion = junk\n", false)]
    [DataRow("[core]\nbare = junk\n", false)]
    [DataRow("[core]\nbare = true\n", true)]
    [DataRow("[junk\n", false)]
    [DataRow("[include]\npath = config\n", false)]
    public void CanBeOpened_EachConfiguration_IsAsInEza(string configuration, bool expected)
    {
        using TemporaryGitRepository repository = Repository();
        repository.WriteGitFile("config", configuration);

        Assert.AreEqual(expected, GitRepositoryFormat.CanBeOpened(repository.Location, GitUserFiles.None));
    }

    [TestMethod]
    public void CanBeOpened_MalformedUserConfiguration_IsFalse()
    {
        using TemporaryGitRepository repository = Repository();
        repository.WriteGitFile("user", "[junk\n");

        Assert.IsFalse(GitRepositoryFormat.CanBeOpened(repository.Location, new GitUserFiles(null, [Path.Combine(repository.GitDirectory, "user")])));
    }

    [TestMethod]
    [DataRow("HEAD")]
    [DataRow("objects")]
    [DataRow("refs")]
    public void CanBeOpened_PartMissing_IsFalse(string part)
    {
        using TemporaryGitRepository repository = Repository();
        string path = Path.Combine(repository.GitDirectory, part);
        if (part == "HEAD")
        {
            File.Delete(path);
        }
        else
        {
            Directory.Delete(path, recursive: true);
        }

        Assert.IsFalse(GitRepositoryFormat.CanBeOpened(repository.Location, GitUserFiles.None));
    }

    [TestMethod]
    public void IsBare_FollowsTheRepositorysOwnConfiguration()
    {
        using TemporaryGitRepository repository = Repository();
        Assert.IsFalse(GitRepositoryFormat.IsBare(repository.Location));

        repository.WriteGitFile("config", "[core]\nbare = true\n");
        Assert.IsTrue(GitRepositoryFormat.IsBare(repository.Location));
    }

    private static TemporaryGitRepository Repository()
    {
        TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/heads/main\n");
        Directory.CreateDirectory(Path.Combine(repository.GitDirectory, "refs"));
        return repository;
    }
}
