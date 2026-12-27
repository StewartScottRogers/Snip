namespace Snip.Eza.Tree;

[TestClass]
public sealed class EzaChildPathTests
{
    // Measured: "eza -R C:" heads "C:src:", where "C:\src" would be the directory of that name at the drive's root.
    [TestMethod]
    [DataRow("C:", "src")]
    [DataRow("z:", "..")]
    public void Join_BelowADriveAloneOnWindows_PutsNoSeparator(string drive, string name)
    {
        Assert.AreEqual(drive + name, EzaChildPath.Join(drive, name, windows: true));
    }

    [TestMethod]
    [DataRow("C:", false)]
    [DataRow("src", true)]
    [DataRow("ab", true)]
    public void Join_BelowAnotherDirectory_JoinsAsThePlatformDoes(string directory, bool windows)
    {
        Assert.AreEqual(Path.Join(directory, "x"), EzaChildPath.Join(directory, "x", windows));
    }

    [TestMethod]
    public void Join_WithoutAPlatform_FollowsTheOneItRunsOn()
    {
        Assert.AreEqual(EzaChildPath.Join("C:", "x", OperatingSystem.IsWindows()), EzaChildPath.Join("C:", "x"));
    }
}
