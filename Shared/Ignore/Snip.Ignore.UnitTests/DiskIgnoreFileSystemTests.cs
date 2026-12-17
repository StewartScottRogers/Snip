namespace Snip.Ignore;

[TestClass]
public sealed class DiskIgnoreFileSystemTests
{
    [TestMethod]
    public void ReadFileAndExists_OverATemporaryDirectory_TellFilesDirectoriesAndNothingApart()
    {
        string directory = Directory.CreateTempSubdirectory("snip-ignore-").FullName;
        try
        {
            string file = Path.Join(directory, "file");
            File.WriteAllBytes(file, [1, 2]);
            DiskIgnoreFileSystem disk = new();

            CollectionAssert.AreEqual(new byte[] { 1, 2 }, disk.ReadFile(file));
            Assert.IsNull(disk.ReadFile(directory));
            Assert.IsNull(disk.ReadFile(Path.Join(directory, "missing")));
            Assert.IsTrue(disk.Exists(file));
            Assert.IsTrue(disk.Exists(directory));
            Assert.IsFalse(disk.Exists(Path.Join(directory, "missing")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
