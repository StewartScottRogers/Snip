namespace Snip.Gdu.Scanner;

/// <summary>The seam's default <see cref="IScanFileSystem.ReadLinkText"/>, on files in a temporary directory.</summary>
[TestClass]
public sealed class IScanFileSystemTests
{
    [TestMethod]
    public void GetMountedDeviceNumbers_NotOverridden_GivesNone()
    {
        IScanFileSystem disk = new NestedDirectories(1);

        Assert.IsEmpty(disk.GetMountedDeviceNumbers());
    }

    [TestMethod]
    public void ReadLinkText_RegularFile_IsNull()
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-link-").FullName;
        try
        {
            string file = Path.Combine(directory, "real.txt");
            File.WriteAllText(file, "x");
            IScanFileSystem disk = new NestedDirectories(1);

            string? text = disk.ReadLinkText(file);

            Assert.IsNull(text);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void ReadLinkText_SymbolicLink_IsItsTextUnresolved()
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-link-").FullName;
        try
        {
            string link = Path.Combine(directory, "up");
            File.CreateSymbolicLink(link, "../real.txt");
            IScanFileSystem disk = new NestedDirectories(1);

            string? text = disk.ReadLinkText(link);

            Assert.AreEqual("../real.txt", text);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
