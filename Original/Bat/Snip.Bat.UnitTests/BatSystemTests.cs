namespace Snip.Bat;

[TestClass]
public sealed class BatSystemTests
{
    [TestMethod]
    public void ReadTextFileIfExists_FileOrNone_GivesItsTextOrNull()
    {
        string directory = Directory.CreateTempSubdirectory("snip-view-").FullName;
        try
        {
            string path = Path.Combine(directory, "config");
            File.WriteAllText(path, "--style=numbers\n");

            Assert.AreEqual("--style=numbers\n", BatSystem.ReadTextFileIfExists(path));
            Assert.IsNull(BatSystem.ReadTextFileIfExists(Path.Combine(directory, "missing")));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public void ForThisProcess_ReadsTheProcessEnvironment()
    {
        BatSystem system = BatSystem.ForThisProcess();

        Assert.AreEqual(OperatingSystem.IsWindows(), system.Windows);
        Assert.AreEqual(Environment.CurrentDirectory, system.CurrentDirectory());
        Assert.AreEqual(Environment.GetEnvironmentVariable("PATH"), system.ReadVariable("PATH"));
        Assert.IsNull(system.ReadLineChanges(Path.Combine(Path.GetTempPath(), "snip-view-no-such-file.txt")));
    }
}
