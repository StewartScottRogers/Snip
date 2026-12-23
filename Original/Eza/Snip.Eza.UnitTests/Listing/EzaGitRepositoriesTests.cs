using Snip.Eza.Git.Repos;
using Snip.Eza.Metadata.Reading;
using Snip.Eza.Tree;

namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaGitRepositoriesTests
{
    private static readonly FileSystemDirectorySource Disk = new(info => new SystemEntryMetadataReader().Read(info.FullName));

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void StatusOf_ReadsOnlyTheRepositoriesAdded(bool windows)
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        HandWrittenRepository.Create(Path.Join(root, "src"), "main", ("main.rs", "old", "old"));
        HandWrittenRepository.Create(Path.Join(root, "empty"), "main");
        EzaGitRepositories repositories = Repositories(fixture, windows);

        Assert.IsFalse(repositories.Hold(Path.Join(root, "src")));
        repositories.Add(root);
        repositories.Add(Path.Join(root, "src", "main.rs"));

        Assert.IsTrue(repositories.Hold(Path.Join(root, "src")));
        Assert.IsFalse(repositories.Hold(Path.Join(root, "empty")));
        Assert.IsFalse(repositories.Hold(Path.Join(root, "src2")));
        Assert.AreEqual("-M", repositories.StatusOf(Path.Join(root, "src", "main.rs"), isDirectory: false).Text);
        Assert.AreEqual("--", repositories.StatusOf(Path.Join(root, "a.txt"), isDirectory: false).Text);
        Assert.AreEqual("--", repositories.StatusOf(Path.Join(root, "src", "..", "a.txt"), isDirectory: false).Text);
        Assert.AreEqual("-N", repositories.StatusOf(Path.Join(root, "src", ".."), isDirectory: true).Text);
        Assert.AreEqual("-N", repositories.StatusOf(Path.Join(root, "src", "..", "..", "..", "..", "..", "..", "..", "..", "..", "..", "..", "..", ".."), isDirectory: true).Text);
    }

    [TestMethod]
    public void StatusOf_NestedRepositoryAddedFirst_AnswersForItsOwnPaths()
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        HandWrittenRepository.Create(root, "main");
        HandWrittenRepository.Create(Path.Join(root, "src"), "main", ("main.rs", string.Empty, string.Empty));
        EzaGitRepositories repositories = Repositories(fixture, OperatingSystem.IsWindows());

        repositories.Add(Path.Join(root, "src"));
        repositories.Add(root);

        Assert.AreEqual("--", repositories.StatusOf(Path.Join(root, "src", "main.rs"), isDirectory: false).Text);
        Assert.AreEqual("-N", repositories.StatusOf(Path.Join(root, "a.txt"), isDirectory: false).Text);
    }

    [TestMethod]
    public void Hold_PathRelativeToTheCurrentDirectory_IsLookedForThere()
    {
        using EzaFixture fixture = new();
        HandWrittenRepository.Create(fixture.Root, "main");
        EzaGitRepositories repositories = Repositories(fixture, OperatingSystem.IsWindows());

        repositories.Add(fixture.Root);

        Assert.IsFalse(repositories.Hold("a.txt"));
    }

    [TestMethod]
    [DataRow("index", "junk")]
    [DataRow("HEAD", "junk")]
    public void UnreadableRepository_HasNoStatusAndIgnoresNothing(string file, string content)
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        HandWrittenRepository.Create(root, "main", (".gitignore", "*.txt", "*.txt"));
        File.WriteAllText(Path.Join(root, ".gitignore"), "*.txt");
        File.WriteAllText(Path.Join(root, ".git", file), content);
        EzaGitRepositories repositories = Repositories(fixture, OperatingSystem.IsWindows());

        repositories.Add(root);

        Assert.IsTrue(repositories.Hold(root));
        Assert.AreEqual("--", repositories.StatusOf(Path.Join(root, "a.txt"), isDirectory: false).Text);
        Assert.IsFalse(repositories.IsIgnored(Path.Join(root, "a.txt"), isDirectory: false));
        Assert.AreSame(GitRepositorySummary.NotRepository, repositories.SummaryOf(root));
    }

    [TestMethod]
    [DataRow("HOME", true)]
    [DataRow("USERPROFILE", true)]
    [DataRow("GIT_CONFIG_GLOBAL", false)]
    public void IsIgnored_GlobalExcludesFile_IsFoundThroughTheHomeDirectory(string variable, bool ignored)
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        HandWrittenRepository.Create(Path.Join(root, "src"), "main");
        File.WriteAllText(Path.Join(root, "ignore"), "*.rs\n");
        File.WriteAllText(Path.Join(root, ".gitconfig"), "[core]\n\texcludesfile = ~/ignore\n");
        fixture.Environment[variable] = variable == "GIT_CONFIG_GLOBAL" ? Path.Join(root, ".gitconfig") : root;
        EzaGitRepositories repositories = Repositories(fixture, OperatingSystem.IsWindows());

        repositories.Add(Path.Join(root, "src"));

        Assert.AreEqual(ignored, repositories.IsIgnored(Path.Join(root, "src", "main.rs"), isDirectory: false));
    }

    // Measured on Linux: a listing reached through a link has its entries' statuses, and the link itself has none.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void StatusOf_ThroughALink_IsTheTargetsOnUnixAndNoneByWindowsRules()
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        HandWrittenRepository.Create(Path.Join(root, "src"), "main");
        string link = Path.Join(root, "link");
        Directory.CreateSymbolicLink(link, Path.Join(root, "src"));

        foreach ((bool windows, string expected) in new[] { (false, "-N"), (true, "--") })
        {
            EzaGitRepositories repositories = Repositories(fixture, windows);
            repositories.Add(link);

            Assert.IsTrue(repositories.Hold(link));
            Assert.AreEqual("--", repositories.StatusOf(link, isDirectory: false).Text);
            Assert.AreEqual(expected, repositories.StatusOf(Path.Join(link, "main.rs"), isDirectory: false).Text);
        }
    }

    private static EzaGitRepositories Repositories(EzaFixture fixture, bool windows) =>
        new(Disk, name => fixture.Environment.GetValueOrDefault(name), windows);
}
