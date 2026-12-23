using Snip.Eza.Git.Status;

namespace Snip.Eza.Git.UnitTests.Status;

/// <summary>Each directory's aggregated columns, as measured from eza 0.23.5 -l --git on repositories git built.</summary>
[TestClass]
public sealed class GitRepositoryStatusDirectoryTests
{
    [TestMethod]
    public void StatusOf_DirectoryThatCannotBeRead_HoldsNothingUntracked()
    {
        using StatusRepository repository = new();
        repository.Tracked("p/f");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("--", repository.Text(status, "gone", isDirectory: true));
    }

    [TestMethod]
    public void StatusOf_DirectoriesOfUnstagedChanges_TakeTheHighestRank()
    {
        using StatusRepository repository = new();
        repository.Tracked("md/m").Disk("md/m", "changed\n").Tracked("md/d")
            .Tracked("dn/d").Disk("dn/n", "new\n")
            .Tracked("onlyd/d")
            .Tracked("tm/m").Disk("tm/m", "changed\n").Head("tm/t", "target", "120000").Index("tm/t", "target", "120000").Disk("tm/t", "regular\n")
            .Tracked("td/d").Head("td/t", "target", "120000").Index("td/t", "target", "120000").Disk("td/t", "regular\n")
            .Tracked("ud/d").Disk("ud/u", "x\n").Index("ud/u", "a\n", stage: 2).Index("ud/u", "b\n", stage: 3)
            .Disk("tu/u", "x\n").Index("tu/u", "a\n", stage: 2).Index("tu/u", "b\n", stage: 3)
            .Head("tu/t", "target", "120000").Index("tu/t", "target", "120000").Disk("tu/t", "regular\n")
            .Disk("uu/u", "x\n").Index("uu/u", "a\n", stage: 2).Index("uu/u", "b\n", stage: 3)
            .Tracked("clean/c");
        foreach (string deleted in new[] { "md/d", "dn/d", "onlyd/d", "td/d", "ud/d" })
        {
            File.Delete(Path.Join(repository.Root, deleted));
        }

        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-M", repository.Text(status, "md", isDirectory: true));
        Assert.AreEqual("-N", repository.Text(status, "dn", isDirectory: true));
        Assert.AreEqual("-D", repository.Text(status, "onlyd", isDirectory: true));
        Assert.AreEqual("-M", repository.Text(status, "tm", isDirectory: true));
        Assert.AreEqual("-D", repository.Text(status, "td", isDirectory: true));
        Assert.AreEqual("-D", repository.Text(status, "ud", isDirectory: true));
        Assert.AreEqual("-T", repository.Text(status, "tu", isDirectory: true));
        Assert.AreEqual("-U", repository.Text(status, "uu", isDirectory: true));
        Assert.AreEqual("--", repository.Text(status, "clean", isDirectory: true));
        Assert.AreEqual("-N", repository.Text(status, string.Empty, isDirectory: true));
    }

    [TestMethod]
    public void StatusOf_DirectoriesOfStagedChanges_TakeTheHighestRankPerColumn()
    {
        using StatusRepository repository = new();
        repository.Tracked("sm/m").Index("sm/m", "staged\n").Disk("sm/m", "staged\n").Head("sm/d", "gone\n")
            .Disk("mi/.gitignore", "*.i\n").Index("mi/.gitignore", "*.i\n").Tracked("mi/x").Disk("mi/x", "changed\n").Disk("mi/z.i", "ignored\n")
            .Tracked("dn/kept").Head("dn/d", "d\n").Disk("dn/d", "d\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("M-", repository.Text(status, "sm", isDirectory: true));
        Assert.AreEqual("NM", repository.Text(status, "mi", isDirectory: true));
        Assert.AreEqual("-I", repository.Text(status, "mi/z.i"));
        Assert.AreEqual("DN", repository.Text(status, "dn", isDirectory: true));
    }

    [TestMethod]
    public void StatusOf_IgnoredContent_DoesNotAggregate()
    {
        using StatusRepository repository = new();
        repository.Tracked(".gitignore", "*.log\nbuild/\n").Tracked("logs/kept.txt").Disk("logs/a.log", "x\n").Disk("logs/deep/b.log", "x\n")
            .Disk("logs/deep/c.log", "x\n").Disk("build/out.bin", "x\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("--", repository.Text(status, "logs", isDirectory: true));
        Assert.AreEqual("-I", repository.Text(status, "build", isDirectory: true));
        Assert.AreEqual("-I", repository.Text(status, "build/out.bin"));
        Assert.AreEqual("--", repository.Text(status, string.Empty, isDirectory: true));
    }

    [TestMethod]
    public void StatusOf_UntrackedFilesDeepInside_MakeEachDirectoryAboveNew()
    {
        using StatusRepository repository = new();
        repository.Tracked("d/kept").Disk("d/dirty/new.txt", "x\n").Tracked("e/kept").Disk("e/target/t.txt", "t\n");
        Directory.CreateSymbolicLink(Path.Join(repository.Root, "e", "link"), Path.Join(repository.Root, "e", "target"));
        File.Delete(Path.Join(repository.Root, "e", "target", "t.txt"));
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-N", repository.Text(status, "d", isDirectory: true));
        Assert.AreEqual("-N", repository.Text(status, "d/dirty", isDirectory: true));
        Assert.AreEqual("-N", repository.Text(status, "e", isDirectory: true), "a link to a directory is an untracked file");
    }
}
