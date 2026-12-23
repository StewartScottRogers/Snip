using Snip.Gdu.Options;

namespace Snip.Gdu;

[TestClass]
public sealed class SystemGduConfigFileSystemTests
{
    [TestMethod]
    public void SystemConfigPath_IsEtcGduYamlOffWindowsOnly()
    {
        Assert.IsNull(Create(windows: true).SystemConfigPath);
        Assert.AreEqual("/etc/gdu.yaml", Create(windows: false).SystemConfigPath);
    }

    [TestMethod]
    [DataRow(true, "USERPROFILE")]
    [DataRow(false, "HOME")]
    public void HomeDirectory_VariableSet_IsItsValue(bool windows, string variable)
    {
        SystemGduConfigFileSystem files = new(windows, name => name == variable ? "/home/me" : null, File.ReadAllText);

        string? home = files.HomeDirectory(out string? error);

        Assert.AreEqual("/home/me", home);
        Assert.IsNull(error);
    }

    [TestMethod]
    [DataRow(true, "%userprofile% is not defined")]
    [DataRow(false, "$HOME is not defined")]
    public void HomeDirectory_VariableUnsetOrEmpty_IsGosError(bool windows, string expected)
    {
        SystemGduConfigFileSystem files = new(windows, _ => "", File.ReadAllText);

        string? home = files.HomeDirectory(out string? error);

        Assert.IsNull(home);
        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void FileExistsAndReadFile_OnATemporaryDirectory_AnswerAsGosStatAndReadFile()
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-config-").FullName;
        try
        {
            string path = Path.Join(directory, "gdu.yaml");
            File.WriteAllText(path, "no-prefix: true\n");
            SystemGduConfigFileSystem files = Create(windows: false);

            Assert.IsTrue(files.FileExists(path));
            Assert.IsTrue(files.FileExists(directory));
            Assert.IsFalse(files.FileExists(Path.Join(directory, "none.yaml")));
            Assert.AreEqual("no-prefix: true\n", files.ReadFile(path).Text);
            Assert.AreEqual($"read {directory}: is a directory", files.ReadFile(directory).Error);
            Assert.AreEqual($"read {directory}: Incorrect function.", Create(windows: true).ReadFile(directory).Error);
            Assert.AreEqual($"open {Path.Join(directory, "none.yaml")}: no such file or directory", files.ReadFile(Path.Join(directory, "none.yaml")).Error);
            Assert.IsTrue(files.ReadFile(Path.Join(directory, "none.yaml")).NotFound);
            Assert.AreEqual("open : no such file or directory", files.ReadFile("").Error);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void ReadFile_MissingDirectoryOrRefused_GivesGosErrorText()
    {
        GduConfigFileRead missing = new SystemGduConfigFileSystem(true, _ => null, _ => throw new DirectoryNotFoundException()).ReadFile("x/c.yaml");
        GduConfigFileRead refused = new SystemGduConfigFileSystem(true, _ => null, _ => throw new UnauthorizedAccessException()).ReadFile("c.yaml");

        Assert.AreEqual("open x/c.yaml: The system cannot find the path specified.", missing.Error);
        Assert.IsTrue(missing.NotFound);
        Assert.AreEqual("open c.yaml: Access is denied.", refused.Error);
        Assert.IsFalse(refused.NotFound);
    }

    private static SystemGduConfigFileSystem Create(bool windows) => new(windows, _ => null, File.ReadAllText);
}
