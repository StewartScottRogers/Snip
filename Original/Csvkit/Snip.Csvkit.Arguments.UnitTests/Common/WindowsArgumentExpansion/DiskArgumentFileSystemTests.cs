using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

namespace Snip.Csvkit.Arguments.UnitTests.Common.WindowsArgumentExpansion;

[TestClass]
public sealed class DiskArgumentFileSystemTests
{
    [TestMethod]
    public void Members_TemporaryDirectory_ReportWhatItHolds()
    {
        string root = Directory.CreateTempSubdirectory("snip-csvkit-arguments-").FullName;
        try
        {
            string file = Path.Join(root, ".a.csv");
            string directory = Path.Join(root, "sub");
            string missing = Path.Join(root, "missing");
            File.WriteAllText(file, "a\n");
            Directory.CreateDirectory(directory);
            DiskArgumentFileSystem fileSystem = new();

            Assert.IsTrue(fileSystem.Exists(file));
            Assert.IsTrue(fileSystem.Exists(directory));
            Assert.IsFalse(fileSystem.Exists(missing));
            Assert.IsTrue(fileSystem.IsDirectory(directory));
            Assert.IsFalse(fileSystem.IsDirectory(file));
            CollectionAssert.AreEquivalent(new[] { ".a.csv", "sub" }, fileSystem.ListNames(root).ToArray());
            Assert.IsEmpty(fileSystem.ListNames(directory));
            Assert.IsEmpty(fileSystem.ListNames(file));
            Assert.IsEmpty(fileSystem.ListNames(missing));
            Assert.IsEmpty(fileSystem.ListNames("a\0b"));
            Assert.IsEmpty(fileSystem.ListNames(" "));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
