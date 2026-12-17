using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Pins DiskGitRepositoryFiles against files in a temporary directory.</summary>
[TestClass]
public sealed class DiskGitRepositoryFilesTests
{
    [TestMethod]
    public void Methods_TemporaryDirectory_ReadTheRealFileSystem()
    {
        string directory = Directory.CreateTempSubdirectory("snip-git-files").FullName;
        try
        {
            string index = Path.Combine(directory, "pack-a.idx");
            File.WriteAllBytes(index, [1, 2]);
            File.WriteAllBytes(Path.Combine(directory, "pack-a.pack"), [3]);
            DiskGitRepositoryFiles files = new();

            Assert.IsTrue(files.FileExists(index));
            Assert.IsFalse(files.FileExists(directory));
            Assert.IsTrue(files.DirectoryExists(directory));
            CollectionAssert.AreEqual(new byte[] { 1, 2 }, files.ReadAllBytes(index));
            CollectionAssert.AreEqual(new[] { index }, files.FilesWithExtension(directory, ".idx").ToArray());
            Assert.IsEmpty(files.FilesWithExtension(Path.Combine(directory, "missing"), ".idx"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
