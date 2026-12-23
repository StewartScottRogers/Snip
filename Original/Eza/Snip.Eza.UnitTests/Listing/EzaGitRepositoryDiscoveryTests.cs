namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaGitRepositoryDiscoveryTests
{
    [TestMethod]
    public void Find_InsideARepository_ReturnsItsTop()
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.Root, "main");

        Assert.AreEqual(fixture.Root, EzaGitRepositoryDiscovery.Find(fixture.PathOf("src", "sub", "lib.rs"))?.WorkTreeDirectory);
    }

    [TestMethod]
    public void Find_GitFolderThatIsNoGitDirectory_LooksFurtherUp()
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.Root, "main");
        Directory.CreateDirectory(fixture.PathOf("src", ".git"));

        Assert.AreEqual(fixture.Root, EzaGitRepositoryDiscovery.Find(fixture.PathOf("src"))?.WorkTreeDirectory);
    }

    [TestMethod]
    [DataRow("junk")]
    [DataRow("gitdir: ../nowhere")]
    public void Find_GitFileNamingNoGitDirectory_StopsTheSearch(string content)
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.Root, "main");
        File.WriteAllText(fixture.PathOf("src", ".git"), content);

        Assert.IsNull(EzaGitRepositoryDiscovery.Find(fixture.PathOf("src", "main.rs")));
    }

    [TestMethod]
    public void Find_GitFileNamingAGitDirectory_ReturnsTheFolderHoldingIt()
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.PathOf("src"), "main");
        File.WriteAllText(fixture.PathOf("empty", ".git"), "gitdir: ../src/.git\n");

        Assert.AreEqual(fixture.PathOf("empty"), EzaGitRepositoryDiscovery.Find(fixture.PathOf("empty"))?.WorkTreeDirectory);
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

        Assert.IsFalse(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.Root));
    }

    [TestMethod]
    public void IsOrHoldsRepository_LooksAtTheArgumentAndTheDirectoriesInIt()
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.PathOf("src"), "main");
        Directory.CreateDirectory(fixture.PathOf("bare"));
        Directory.Move(fixture.PathOf("src", ".git"), fixture.PathOf("bare", "b"));
        HandWrittenRepository.Create(fixture.PathOf("src"), "main");

        Assert.IsTrue(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.PathOf("src")));
        Assert.IsTrue(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.Root));
        Assert.IsTrue(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.PathOf("bare")));
        Assert.IsFalse(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.PathOf("bare", "b")));
        Assert.IsFalse(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.PathOf("src", "sub")));
        Assert.IsFalse(EzaGitRepositoryDiscovery.IsOrHoldsRepository(fixture.PathOf("src", "main.rs")));
    }
}
