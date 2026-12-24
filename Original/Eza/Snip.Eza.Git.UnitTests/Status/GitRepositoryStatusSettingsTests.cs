using Snip.Eza.Git.Status;

namespace Snip.Eza.Git.UnitTests.Status;

/// <summary>What the repository's settings and flags change in eza 0.23.5 -l --git, as measured.</summary>
[TestClass]
public sealed class GitRepositoryStatusSettingsTests
{
    [TestMethod]
    [DataRow("", "-M")]
    [DataRow("[core]\n\tfilemode = true\n", "-M")]
    [DataRow("[core]\n\tfilemode = junk\n", "-M")]
    [DataRow("[core]\n\tfilemode = false\n", "--")]
    public void StatusOf_ExecutableBitThatDiffers_CountsUnlessFilemodeIsOff(string configuration, string expected)
    {
        using StatusRepository repository = new();
        repository.Head("run", "x\n", "100755").Index("run", "x\n", "100755").Disk("run", "x\n").GitFile("config", configuration);

        Assert.AreEqual(expected, repository.Text(repository.Open(), "run"));
    }

    [TestMethod]
    public void StatusOf_LinkCheckedOutAsAChangedFile_IsOfAnotherTypeEvenWithoutLinks()
    {
        using StatusRepository repository = new();
        repository.Head("l", "target", "120000").Index("l", "target", "120000").Disk("l", "other").GitFile("config", "[core]\n\tsymlinks = false\n");

        Assert.AreEqual("-T", repository.Text(repository.Open(), "l"));
    }

    [TestMethod]
    public void StatusOf_WorkTreeSetElsewhere_LeavesTheFolderItselfWithout()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Disk("elsewhere/n", "n\n").GitFile("config", "[core]\n\tworktree = ../elsewhere\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual(Path.Join(repository.Root, "elsewhere"), status.WorkTreeDirectory);
        Assert.AreEqual("--", repository.Text(status, "f"));
        Assert.AreEqual("-N", repository.Text(status, "elsewhere/n"));
    }

    [TestMethod]
    [DataRow("[core]\n\tworktree =\n")]
    [DataRow("[core]\n\tignorecase = junk\n")]
    public void Open_SettingThatCannotBeFollowed_Throws(string configuration)
    {
        using StatusRepository repository = new();
        repository.Tracked("f").GitFile("config", configuration);

        Assert.ThrowsExactly<InvalidDataException>(repository.Open);
    }

    [TestMethod]
    public void Open_CommandsInTheConfiguration_AreNeverRun()
    {
        using StatusRepository repository = new();
        repository.Tracked(".gitattributes", "* filter=f\n").Tracked("f").Disk("f", "changed\n")
            .GitFile("config", "[core]\n\tfsmonitor = \"echo ran > ran\"\n\thooksPath = hooks\n[filter \"f\"]\n\tclean = \"echo ran > ran\"\n\tprocess = \"echo ran > ran\"\n");

        Assert.AreEqual("-M", repository.Text(repository.Open(), "f"));
        Assert.IsFalse(File.Exists(Path.Join(repository.Root, "ran")));
    }

    [TestMethod]
    public void Open_NullArguments_Throw()
    {
        using StatusRepository repository = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => GitRepositoryStatus.Open(null!, repository.UserFiles));
        Assert.ThrowsExactly<ArgumentNullException>(() => GitRepositoryStatus.Open(repository.Repository.Location, null!));
    }

    [TestMethod]
    public void StatusOf_IgnoreFileThatIsADirectory_HoldsNoPatterns()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Disk("d/.gitignore/x", "x\n").Disk("d/n", "n\n");

        Assert.AreEqual("-N", repository.Text(repository.Open(), "d/n"));
    }

    [TestMethod]
    public void StatusOf_FileAssumedUnchanged_IsUnmodifiedWhateverItHolds()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").AssumeUnchanged("f").Disk("f", "changed\n");

        Assert.AreEqual("--", repository.Text(repository.Open(), "f"));
    }

    [TestMethod]
    public void StatusOf_WorkTreeThatIsNotThere_HasEveryFileDeleted()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").GitFile("config", "[core]\n\tworktree = ../gone\n");

        Assert.AreEqual("-D", repository.Open().StatusOf(Path.Join(repository.Root, "gone", "f"), isDirectory: false).Text);
    }
}
