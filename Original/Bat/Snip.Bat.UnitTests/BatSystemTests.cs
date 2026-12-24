namespace Snip.Bat;

[TestClass]
public sealed class BatSystemTests
{
    [TestMethod]
    public void ReadUtf8TextOrNull_FileOrNone_GivesItsTextOrNull()
    {
        string directory = Directory.CreateTempSubdirectory("snip-view-").FullName;
        try
        {
            string path = Path.Combine(directory, "config");
            File.WriteAllText(path, "--style=numbers\n");

            Assert.AreEqual("--style=numbers\n", BatSystem.ReadUtf8TextOrNull(path));
            Assert.IsNull(BatSystem.ReadUtf8TextOrNull(Path.Combine(directory, "missing")));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    [DataRow(new byte[] { 0xEF, 0xBB, 0xBF, (byte)'-', (byte)'n' }, "\uFEFF-n", DisplayName = "UTF-8 with a byte order mark")]
    [DataRow(new byte[] { 0xFF, 0xFE, (byte)'-', 0, (byte)'n', 0 }, null, DisplayName = "UTF-16")]
    [DataRow(new byte[] { (byte)'-', (byte)'n', (byte)'\n', 0xFF }, null, DisplayName = "not UTF-8")]
    [DataRow(new byte[0], "", DisplayName = "empty")]
    public void ReadUtf8TextOrNull_Bytes_AreReadAsRustReadsThem(byte[] bytes, string? expected)
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(path, bytes);

            Assert.AreEqual(expected, BatSystem.ReadUtf8TextOrNull(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ReadUtf8TextOrNull_DirectoryOrFileInUse_IsNull()
    {
        string path = Path.GetTempFileName();
        try
        {
            using FileStream inUse = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

            Assert.IsNull(BatSystem.ReadUtf8TextOrNull(path));
            Assert.IsNull(CanonicalPath.Of(path));
            Assert.IsNull(BatSystem.ReadUtf8TextOrNull(Path.GetTempPath()));
        }
        finally
        {
            File.Delete(path);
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
