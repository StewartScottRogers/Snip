namespace Snip.Bat;

[TestClass]
public sealed class CanonicalPathTests
{
    private readonly string directory = Directory.CreateTempSubdirectory("snip-view-").FullName;
    private string file = string.Empty;

    [TestInitialize]
    public void CreateFile()
    {
        file = Path.Combine(directory, "config");
        File.WriteAllText(file, string.Empty);
    }

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(directory, true);

    [TestMethod]
    public void Of_OtherSpellingsOfOnePath_AreEqual()
    {
        string? canonical = CanonicalPath.Of(file);

        Assert.IsNotNull(canonical);
        Assert.AreEqual(canonical, CanonicalPath.Of(Path.Combine(directory, ".", "config")));
        Assert.AreEqual(canonical, CanonicalPath.Of(Path.Combine(directory, "..", Path.GetFileName(directory), "config")));
        Assert.AreEqual(canonical, CanonicalPath.Of(Path.GetRelativePath(Environment.CurrentDirectory, file)));
    }

    [TestMethod]
    public void Of_AnotherFile_Differs()
    {
        string other = Path.Combine(directory, "other");
        File.WriteAllText(other, string.Empty);

        Assert.AreNotEqual(CanonicalPath.Of(file), CanonicalPath.Of(other));
    }

    [TestMethod]
    public void Of_NoFile_IsNull() => Assert.IsNull(CanonicalPath.Of(Path.Combine(directory, "missing")));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Of_OtherCaseOnWindows_IsEqual() => Assert.AreEqual(CanonicalPath.Of(file), CanonicalPath.Of(file.ToUpperInvariant()));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Of_ADeviceOfWindows_IsNull() => Assert.IsNull(CanonicalPath.Of("NUL"));

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Of_ALinkedFileOrDirectory_IsWhatItLeadsTo()
    {
        string fileLink = Path.Combine(directory, "file-link");
        string directoryLink = Path.Combine(directory, "directory-link");
        File.CreateSymbolicLink(fileLink, file);
        Directory.CreateSymbolicLink(directoryLink, directory);

        Assert.AreEqual(CanonicalPath.Of(file), CanonicalPath.Of(fileLink));
        Assert.AreEqual(CanonicalPath.Of(file), CanonicalPath.Of(Path.Combine(directoryLink, "config")));
    }
}
