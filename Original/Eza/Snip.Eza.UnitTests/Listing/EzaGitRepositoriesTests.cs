using Snip.Eza.Git.Repos;
using Snip.Eza.Metadata.Reading;
using Snip.Eza.Tree;

namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaGitRepositoriesTests
{
    private static readonly FileSystemDirectorySource Disk = new((path, _) => new SystemEntryMetadataReader().Read(path));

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
        repositories.Add(Path.Join(root, "src"));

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
    public void EveryQuestion_DirectoryThatIsNotUtf8OffWindows_NeverReadsTheRepositoryBesideIt()
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        string beside = Path.Join(root, "d\uFFFD");
        string bytes = Path.Join(root, "d\uDCFF");
        HandWrittenRepository.Create(beside, "main", ("main.rs", string.Empty, string.Empty));
        EzaGitRepositories repositories = Repositories(fixture, windows: false);

        repositories.Add(bytes);

        Assert.IsFalse(repositories.Hold(bytes));
        Assert.IsFalse(repositories.ShowRepositoriesFor(bytes));
        Assert.AreSame(GitRepositorySummary.NotRepository, repositories.SummaryOf(bytes, readsState: true));
        repositories.Add(beside);
        Assert.IsTrue(repositories.ShowRepositoriesFor(beside));
        Assert.AreEqual("-N", repositories.StatusOf(Path.Join(beside, "new"), isDirectory: false).Text);
        Assert.AreEqual("--", repositories.StatusOf(Path.Join(bytes, "new"), isDirectory: false).Text);
        Assert.AreEqual("-N", repositories.StatusOf(Path.Join(beside, "new\uDCFF"), isDirectory: false).Text);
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
        Assert.AreSame(GitRepositorySummary.NotRepository, repositories.SummaryOf(root, readsState: true));
        Assert.AreEqual(file == "index" ? "main" : "-", repositories.SummaryOf(root, readsState: false).BranchText);
    }

    [TestMethod]
    [DataRow("HOME")]
    [DataRow("USERPROFILE")]
    [DataRow("GIT_CONFIG_GLOBAL")]
    public void IsIgnored_GlobalExcludesFile_IsFoundThroughTheVariablesEzaReads(string variable)
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        HandWrittenRepository.Create(Path.Join(root, "src"), "main");
        File.WriteAllText(Path.Join(root, "ignore"), "*.rs\n");
        File.WriteAllText(Path.Join(root, ".gitconfig"), "[core]\n\texcludesfile = " + (variable == "GIT_CONFIG_GLOBAL" ? Path.Join(root, "ignore").Replace('\\', '/') : "~/ignore") + "\n");
        fixture.Environment[variable] = variable == "GIT_CONFIG_GLOBAL" ? Path.Join(root, ".gitconfig") : root;
        EzaGitRepositories repositories = Repositories(fixture, OperatingSystem.IsWindows());

        repositories.Add(Path.Join(root, "src"));

        // USERPROFILE names the home directory to eza's Windows build alone.
        Assert.AreEqual(variable != "USERPROFILE" || OperatingSystem.IsWindows(), repositories.IsIgnored(Path.Join(root, "src", "main.rs"), isDirectory: false));
    }

    [TestMethod]
    [DataRow("src")]
    [DataRow("a.txt")]
    public void SummaryOf_WhatIsNoRepository_IsNone(string name)
    {
        using EzaFixture fixture = new();

        Assert.AreSame(GitRepositorySummary.NotRepository, Repositories(fixture, OperatingSystem.IsWindows()).SummaryOf(fixture.PathOf(name), readsState: true));
    }

    [TestMethod]
    public void StatusOf_LinksInsideTheRepository_ShowTheirTargetsStatus()
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        HandWrittenRepository.Create(root, "main", (".gitignore", "*.log\n", "*.log\n"), ("src/main.rs", "old", "old"));
        File.WriteAllText(Path.Join(root, ".gitignore"), "*.log\n");
        File.WriteAllText(Path.Join(root, "x.log"), "x");
        File.CreateSymbolicLink(Path.Join(root, "toFile"), Path.Join("src", "main.rs"));
        File.CreateSymbolicLink(Path.Join(root, "toIgnored"), "x.log");
        Directory.CreateSymbolicLink(Path.Join(root, "toFolder"), "src");
        File.CreateSymbolicLink(Path.Join(root, "toNothing"), "nothing");
        File.CreateSymbolicLink(Path.Join(root, "loop1"), "loop2");
        File.CreateSymbolicLink(Path.Join(root, "loop2"), "loop1");

        foreach (bool windows in new[] { true, false })
        {
            EzaGitRepositories repositories = Repositories(fixture, windows);
            repositories.Add(root);
            string Status(string name) => repositories.StatusOf(Path.Join(root, name), isDirectory: false).Text;

            Assert.AreEqual("-M", Status("toFile"));
            Assert.AreEqual("-I", Status("toIgnored"));
            Assert.AreEqual("--", Status("toFolder"));
            Assert.AreEqual("-M", repositories.StatusOf(Path.Join(root, "toFolder", "main.rs"), isDirectory: false).Text);
            Assert.AreEqual("-N", Status("toNothing"));
            Assert.AreEqual("-N", Status("loop1"));
        }
    }

    [TestMethod]
    public void Add_LoopingLink_FindsItsRepositoryByWindowsRulesOnly()
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        HandWrittenRepository.Create(root, "main");
        File.CreateSymbolicLink(Path.Join(root, "self"), "self");

        foreach (bool windows in new[] { true, false })
        {
            EzaGitRepositories repositories = Repositories(fixture, windows);
            repositories.Add(Path.Join(root, "self"));

            Assert.AreEqual(windows, repositories.Hold(root));
        }
    }

    // Measured: eza's Windows build looks a broken link up only by a path given in full.
    [TestMethod]
    public void StatusOf_BrokenLinkByARelativePath_HasNoneByWindowsRules()
    {
        using FolderHere folder = new();
        HandWrittenRepository.Create(folder.FullPath, "main");
        File.CreateSymbolicLink(Path.Join(folder.FullPath, "broken"), "nothing");
        EzaGitRepositories repositories = new(_ => null, windows: true);
        repositories.Add(folder.Name);

        Assert.AreEqual("--", repositories.StatusOf(Path.Join(folder.Name, "broken"), isDirectory: false).Text);

        repositories = new(_ => null, windows: true);
        repositories.Add(folder.FullPath);
        Assert.AreEqual("-N", repositories.StatusOf(Path.Join(folder.FullPath, "broken"), isDirectory: false).Text);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void StatusOf_PathInAnotherCaseThanOnDisk_IsTheEntrysOwn()
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        HandWrittenRepository.Create(root, "main", ("src/main.rs", "old", "old"));
        EzaGitRepositories repositories = Repositories(fixture, windows: true);
        string argument = Path.Join(root.ToUpperInvariant(), "SRC");
        repositories.Add(argument);

        Assert.AreEqual("-N", repositories.StatusOf(argument, isDirectory: true).Text);
        Assert.AreEqual("-M", repositories.StatusOf(Path.Join(argument, "MAIN.RS"), isDirectory: false).Text);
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
        new(name => fixture.Environment.GetValueOrDefault(name), windows);

    // Measured: which repository answers for a path goes by the argument as typed or by where the path leads.
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void StatusOf_ParentOfTheTop_HasOneOnlyUnderTheArgument(bool windows)
    {
        using EzaFixture fixture = new();
        string source = Path.Join(Disk.IdentityOf(fixture.Root), "src");
        HandWrittenRepository.Create(source, "main");
        EzaGitRepositories byFile = Repositories(fixture, windows);
        byFile.Add(Path.Join(source, "main.rs"));
        EzaGitRepositories byTop = Repositories(fixture, windows);
        byTop.Add(source + Path.DirectorySeparatorChar + ".");

        Assert.AreEqual("--", byFile.StatusOf(Path.Join(source, ".."), isDirectory: true).Text);
        Assert.AreEqual("-N", byTop.StatusOf(Path.Join(source, ".."), isDirectory: true).Text);
    }

    [TestMethod]
    public void StatusOf_BrokenLink_HasOneOnlyUnderTheArgumentAndThroughNoOtherLink()
    {
        using EzaFixture fixture = new();
        string root = Disk.IdentityOf(fixture.Root);
        HandWrittenRepository.Create(root, "main");
        string broken = Path.Join(root, "src", "broken");
        File.CreateSymbolicLink(broken, "nothing");
        Directory.CreateSymbolicLink(Path.Join(root, "link"), "src");
        EzaGitRepositories byTop = Repositories(fixture, OperatingSystem.IsWindows());
        byTop.Add(root);
        EzaGitRepositories byFile = Repositories(fixture, OperatingSystem.IsWindows());
        byFile.Add(Path.Join(root, "a.txt"));

        Assert.AreEqual("-N", byTop.StatusOf(broken, isDirectory: false).Text);
        Assert.AreEqual("--", byTop.StatusOf(Path.Join(root, "link", "broken"), isDirectory: false).Text);
        Assert.AreEqual("--", byFile.StatusOf(broken, isDirectory: false).Text);
    }
}
