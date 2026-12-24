namespace Snip.Eza.Git.Files;

[TestClass]
public sealed class GitPathInRepositoryTests
{
    private static readonly string Base = Path.GetFullPath("/r/.git");

    [TestMethod]
    public void Resolve_RelativeAndFullPaths_AreFull()
    {
        Assert.AreEqual(Path.GetFullPath("/r/x"), GitPathInRepository.Resolve(Base, "../x"));
        Assert.AreEqual(Path.GetFullPath("/other"), GitPathInRepository.Resolve(Base, Path.GetFullPath("/other")));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("a\0b")]
    public void Resolve_NoPath_IsNull(string path) => Assert.IsNull(GitPathInRepository.Resolve(Base, path));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Resolve_NetworkShare_IsRefusedUnlessTheRepositoryIsOnOne()
    {
        Assert.IsNull(GitPathInRepository.Resolve(Base, @"\\host.invalid\share\x"));
        Assert.IsNull(GitPathInRepository.Resolve(Base, "//host.invalid/share/x"));
        Assert.AreEqual(@"\\host.invalid\share\x", GitPathInRepository.Resolve(@"\\host.invalid\share\r", @"..\x"));
    }
}
