using Snip.Eza.Git.UnitTests.Objects;

namespace Snip.Eza.Git.Files;

[TestClass]
public sealed class GitFileReaderTests
{
    [TestMethod]
    public void Read_NothingThere_IsNull()
    {
        using TemporaryGitRepository repository = new();

        Assert.IsNull(GitFileReader.Read(Path.Combine(repository.Root, "gone")));
        Assert.IsNull(GitFileReader.ReadSmallText(Path.Combine(repository.Root, "gone")));
    }

    [TestMethod]
    public void Read_ADirectory_Throws()
    {
        using TemporaryGitRepository repository = new();

        Assert.ThrowsExactly<InvalidDataException>(() => GitFileReader.Read(repository.Root));
    }

    [TestMethod]
    public void Read_LongerThanAllowed_Throws()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteFile("f", "abcd");
        string path = Path.Combine(repository.Root, "f");

        Assert.HasCount(4, GitFileReader.Read(path, 4)!);
        Assert.ThrowsExactly<InvalidDataException>(() => GitFileReader.Read(path, 3));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Read_ADeviceThatNeverEnds_Throws()
    {
        using TemporaryGitRepository repository = new();
        string link = Path.Combine(repository.Root, "zero");
        File.CreateSymbolicLink(link, "/dev/zero");

        Assert.ThrowsExactly<InvalidDataException>(() => GitFileReader.ReadSmallText(link));
    }
}
