using System.Diagnostics;
using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Status;

namespace Snip.Eza.Git.UnitTests.Status;

/// <summary>What eza 0.23.5 -l --git shows for ignored and untracked entries around tracked ones, as measured on repositories git built.</summary>
[TestClass]
public sealed class GitRepositoryStatusUntrackedTests
{
    [TestMethod]
    public void StatusOf_IgnoredDirectoryHoldingATrackedFile_HasNoStatusNorHasWhatIsInIt()
    {
        using StatusRepository repository = new();
        repository.Tracked(".gitignore", "ign/\n").Tracked("ign/t").Disk("ign/u", "u\n").Disk("ign/sub/x", "x\n").Disk("ign/deep/er/y", "y\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("--", repository.Text(status, "ign", isDirectory: true));
        Assert.AreEqual("--", repository.Text(status, "ign/t"));
        Assert.AreEqual("--", repository.Text(status, "ign/u"));
        Assert.IsFalse(status.IsIgnored(Path.Join(repository.Root, "ign", "u"), isDirectory: false), "--git-ignore keeps it");
        Assert.AreEqual("-I", repository.Text(status, "ign/sub", isDirectory: true), "no tracked file is in it");
        Assert.AreEqual("-I", repository.Text(status, "ign/deep/er/y"));
    }

    [TestMethod]
    public void StatusOf_PatternOfEverything_IgnoresTheTopToo()
    {
        using StatusRepository repository = new();
        repository.Tracked(".gitignore", "*\n!kept\n").Tracked("t").Disk("u", "u\n").Disk("kept", "k\n").Disk("d/u", "u\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("--", repository.Text(status, "u"));
        Assert.AreEqual("-N", repository.Text(status, "kept"));
        Assert.AreEqual("-I", repository.Text(status, "d", isDirectory: true));
    }

    [TestMethod]
    [DataRow("*", "--")]
    [DataRow("/*", "--")]
    [DataRow("**/", "-N")]
    [DataRow("*\n!*/", "-I")]
    [DataRow("u", "-I")]
    [DataRow("# *", "-N")]
    public void StatusOf_UntrackedFileAtTheTop_DependsOnWhetherThePatternIgnoresTheTop(string pattern, string expected)
    {
        using StatusRepository repository = new();
        repository.Tracked("t").GitFile("info/exclude", pattern + "\n");
        repository.Disk("u", "u\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual(expected == "-N" && pattern == "**/" ? "--" : expected, repository.Text(status, "u"));
    }

    [TestMethod]
    public void StatusOf_NestedRepository_IsNewWithNothingShownBelowIt()
    {
        using StatusRepository repository = new();
        repository.Tracked("t").Tracked(".gitignore", "*.log\n")
            .Disk("real/.git/HEAD", "ref: refs/heads/main\n").Disk("real/deep/f", "f\n")
            .Disk("junk/.git", "junk\n").Disk("junk/f", "f\n")
            .Disk("logs/.git/HEAD", "x\n").Disk("logs/deep/a.log", "x\n");
        Directory.CreateDirectory(Path.Join(repository.Root, "hollow", ".git"));
        repository.Disk("hollow/f", "f\n");
        GitRepositoryStatus status = repository.Open();

        foreach (string name in new[] { "real", "junk", "hollow" })
        {
            Assert.AreEqual("-N", repository.Text(status, name, isDirectory: true), name);
            Assert.AreEqual("-N", status.StatusOfLinkedDirectory(Path.Join(repository.Root, name)).Text, name);
        }

        Assert.AreEqual("--", repository.Text(status, "real/deep", isDirectory: true));
        Assert.AreEqual("--", repository.Text(status, "real/deep/f"));
        Assert.AreEqual("--", repository.Text(status, "hollow/.git", isDirectory: true));
        Assert.AreEqual("--", repository.Text(status, "junk/f"));
        Assert.AreEqual("-I", repository.Text(status, "logs", isDirectory: true), "it holds nothing git would keep");
        Assert.AreEqual("-I", repository.Text(status, "logs/deep/a.log"));
        Assert.AreEqual("-N", repository.Text(status, string.Empty, isDirectory: true));
    }

    [TestMethod]
    public void StatusOf_NestedRepositoryWithTrackedFiles_IsAnOrdinaryDirectory()
    {
        using StatusRepository repository = new();
        repository.Tracked("in/t").Disk("in/.git/HEAD", "x\n").Disk("in/u", "u\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-N", repository.Text(status, "in/u"));
        Assert.AreEqual("--", repository.Text(status, "in/.git", isDirectory: true));
        Assert.AreEqual("--", repository.Text(status, "in/.git/HEAD"));
        Assert.AreEqual("-I", status.StatusOfLinkedDirectory(Path.Join(repository.Root, ".git")).Text);
        Assert.AreEqual("--", status.StatusOfLinkedDirectory(Path.Join(repository.Root, "in")).Text, "a link to a directory shows what git has for the directory itself");
        Assert.AreEqual("--", status.StatusOfLinkedDirectory(repository.Root).Text);
        Assert.AreEqual("--", status.StatusOfLinkedDirectory(Path.GetDirectoryName(repository.Root)!).Text);
    }

    [TestMethod]
    public void StatusOf_GitFileInAnOrdinaryDirectoryOfTrackedFiles_HasNoStatus()
    {
        using StatusRepository repository = new();
        repository.Tracked("in/t").Disk("in/.git", "junk\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("--", repository.Text(status, "in/.git"));
        Assert.AreEqual("-I", repository.Text(status, ".git"));
        Assert.AreEqual("--", repository.Text(status, "in", isDirectory: true));
    }

    [TestMethod]
    public void StatusOf_IgnoreCaseOn_MatchesPatternsAndTrackedNamesInEitherCase()
    {
        using StatusRepository repository = new();
        repository.Tracked(".gitignore", "*.LOG\nBuild/\n!keep.LOG\n").Disk("a.log", "x\n").Disk("keep.log", "x\n").Disk("build/o", "o\n")
            .Head("Upper", "base\n").Index("Upper", "base\n").Disk("upper", "changed\n")
            .Head("Dir/F", "base\n").Index("Dir/F", "base\n").Disk("dir/f", "base\n")
            .GitFile("config", "[core]\n\tignorecase = true\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-I", repository.Text(status, "a.log"));
        Assert.AreEqual("-N", repository.Text(status, "keep.log"));
        Assert.AreEqual("-I", repository.Text(status, "build", isDirectory: true));
        Assert.AreEqual("-M", repository.Text(status, "Upper"));
        Assert.AreEqual("--", repository.Text(status, "Dir/F"), "found on disk through a directory in another case");
        Assert.AreEqual("--", repository.Text(status, "upper"), "eza looks the status up by the name git recorded");
        Assert.IsFalse(status.IsIgnored(Path.Join(repository.Root, "upper"), isDirectory: false));
    }

    [TestMethod]
    public void StatusOf_FileUnstagedInAnotherCase_CountsUnderTheNameHeadHas()
    {
        using StatusRepository repository = new();
        repository.Tracked("t").Head("Dir/F", "base\n").Disk("dir/f", "base\n").GitFile("config", "[core]\n\tignorecase = true\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("DN", repository.Text(status, "Dir", isDirectory: true));
        Assert.AreEqual("--", repository.Text(status, "dir", isDirectory: true));
        Assert.AreEqual("DN", repository.Text(status, string.Empty, isDirectory: true));
    }

    [TestMethod]
    public void StatusOf_NamesThatAreNotUtf8_AreMatchedAsDotNetReadsThem()
    {
        using StatusRepository repository = new();
        repository.Tracked("t").Disk("z\uFFFDq", "z\n").Head("d\uFFFD/x", "x\n").Index("d\uFFFD/x", "x\n");
        File.WriteAllBytes(Path.Join(repository.Root, ".gitignore"), [(byte)'z', 0xff, (byte)'*', (byte)'\n']);
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-I", repository.Text(status, "z\uFFFDq"));
        Assert.AreEqual("--", repository.Text(status, "d\uFFFD/x"), "its folder cannot be opened, so it is not known to be gone");
    }

    [TestMethod]
    public void StatusOf_IgnoreCaseOff_TellsNamesApart()
    {
        using StatusRepository repository = new();
        repository.Tracked(".gitignore", "*.LOG\n").Disk("a.log", "x\n").Head("Upper", "base\n").Index("Upper", "base\n").Disk("upper", "base\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-N", repository.Text(status, "a.log"));
        Assert.AreEqual("-N", repository.Text(status, "upper"));
        Assert.AreEqual("-D", repository.Text(status, "Upper"));
    }

    [TestMethod]
    public void Open_IgnoreCaseFromTheUsersConfiguration_IsHeeded()
    {
        using StatusRepository repository = new();
        repository.Tracked(".gitignore", "*.LOG\n").Disk("a.log", "x\n").GitFile("user", "[core]\n\tignorecase\n").GitFile("excludes", "b\n").Disk("b", "b\n");
        repository.UserFiles = new GitUserFiles(Path.Join(repository.Repository.GitDirectory, "excludes"), [Path.Join(repository.Repository.GitDirectory, "user")]);
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-I", repository.Text(status, "a.log"));
        Assert.AreEqual("-I", repository.Text(status, "b"));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void StatusOf_Pipe_IsNeitherNewNorReadAndMakesATrackedFileDeleted()
    {
        using StatusRepository repository = new();
        repository.Tracked("t").Head("d/was", "x\n").Index("d/was", "x\n", staleStat: true).Disk("d/keep", "k\n").Index("d/keep", "k\n").Head("d/keep", "k\n");
        MakePipe(Path.Join(repository.Root, "p"));
        MakePipe(Path.Join(repository.Root, "d", "was"));
        MakePipe(Path.Join(repository.Root, "d", ".gitignore"));
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("--", repository.Text(status, "p"));
        Assert.AreEqual("-D", repository.Text(status, "d/was"));
        Assert.AreEqual("-D", repository.Text(status, string.Empty, isDirectory: true));
    }

    private static void MakePipe(string path)
    {
        using Process mkfifo = Process.Start("mkfifo", [path]);
        mkfifo.WaitForExit();
    }
}
