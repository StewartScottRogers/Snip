using Snip.Eza.Git.Configuration;

namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaGitRepositoryDiscoveryTests
{
    [TestMethod]
    public void Find_InsideARepository_ReturnsItsTop()
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.Root, "main");

        Assert.AreEqual(fixture.Root, EzaGitRepositoryDiscovery.Find(fixture.PathOf("src", "sub", "lib.rs"), GitUserFiles.None)?.WorkTreeDirectory);
    }

    [TestMethod]
    public void Find_GitFolderThatIsNoGitDirectory_LooksFurtherUp()
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.Root, "main");
        Directory.CreateDirectory(fixture.PathOf("src", ".git"));

        Assert.AreEqual(fixture.Root, EzaGitRepositoryDiscovery.Find(fixture.PathOf("src"), GitUserFiles.None)?.WorkTreeDirectory);
    }

    [TestMethod]
    [DataRow("junk")]
    [DataRow("gitdir: ../nowhere")]
    public void Find_GitFileNamingNoGitDirectory_StopsTheSearch(string content)
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.Root, "main");
        File.WriteAllText(fixture.PathOf("src", ".git"), content);

        Assert.IsNull(EzaGitRepositoryDiscovery.Find(fixture.PathOf("src", "main.rs"), GitUserFiles.None));
    }

    [TestMethod]
    public void Find_GitFileNamingAGitDirectory_ReturnsTheFolderHoldingIt()
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.PathOf("src"), "main");
        File.WriteAllText(fixture.PathOf("empty", ".git"), "gitdir: ../src/.git\n");

        Assert.AreEqual(fixture.PathOf("empty"), EzaGitRepositoryDiscovery.Find(fixture.PathOf("empty"), GitUserFiles.None)?.WorkTreeDirectory);
    }

    [TestMethod]
    [DataRow("HEAD")]
    [DataRow("objects")]
    [DataRow("refs")]
    public void IsOrHoldsRepository_GitFolderMissingAPart_IsFalse(string missing)
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.PathOf("src"), "main");
        string part = fixture.PathOf("src", ".git", missing);
        if (Directory.Exists(part))
        {
            Directory.Delete(part, recursive: true);
        }
        else
        {
            File.Delete(part);
        }

        Assert.IsFalse(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.Root, GitUserFiles.None));
    }

    [TestMethod]
    public void IsOrHoldsRepository_LooksAtTheArgumentAndTheDirectoriesInIt()
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.PathOf("src"), "main");
        Directory.CreateDirectory(fixture.PathOf("bare"));
        Directory.Move(fixture.PathOf("src", ".git"), fixture.PathOf("bare", "b"));
        HandWrittenRepository.Create(fixture.PathOf("src"), "main");

        Assert.IsTrue(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.PathOf("src"), GitUserFiles.None));
        Assert.IsTrue(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.Root, GitUserFiles.None));
        Assert.IsTrue(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.PathOf("bare"), GitUserFiles.None));
        Assert.IsFalse(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.PathOf("bare", "b"), GitUserFiles.None));
        Assert.IsFalse(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.PathOf("src", "sub"), GitUserFiles.None));
        Assert.IsFalse(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.PathOf("src", "main.rs"), GitUserFiles.None));
    }

    [TestMethod]
    [DataRow("[core]\n\tbare = true\n", true)]
    [DataRow("[core]\n\trepositoryformatversion = 9\n", false)]
    [DataRow("[junk\n", false)]
    public void Find_BareRepositoryOrOneThatCannotBeOpened_IsNull(string configuration, bool showsRepositories)
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.PathOf("src"), "main");
        File.WriteAllText(fixture.PathOf("src", ".git", "config"), configuration);

        Assert.IsNull(EzaGitRepositoryDiscovery.Find(fixture.PathOf("src"), GitUserFiles.None));
        Assert.AreEqual(showsRepositories, EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.PathOf("src"), GitUserFiles.None));
    }

    [TestMethod]
    public void IsOrHoldsRepository_RelativeArgumentWithAnInclude_ReadsIt()
    {
        using FolderHere folder = new();
        HandWrittenRepository.Create(folder.FullPath, "main");
        File.WriteAllText(Path.Join(folder.FullPath, ".git", "config"), "[include]\n\tpath = more\n");
        Assert.IsTrue(EzaGitRepositoryDiscovery.IsOrHoldsRepository(folder.Name, GitUserFiles.None));

        File.WriteAllText(Path.Join(folder.FullPath, ".git", "more"), "[junk");
        Assert.IsFalse(EzaGitRepositoryDiscovery.IsOrHoldsRepository(folder.Name, GitUserFiles.None));
    }
}
