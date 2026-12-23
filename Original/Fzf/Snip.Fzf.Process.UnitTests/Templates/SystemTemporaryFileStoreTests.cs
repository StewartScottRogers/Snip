using System.Text;
using Snip.SideEffects;

namespace Snip.Fzf.Process.Templates;

/// <summary>Writes and deletes real files, only inside a temporary directory each test creates and deletes.</summary>
[TestClass]
public sealed class SystemTemporaryFileStoreTests
{
    [TestMethod]
    public void Create_Content_WritesItAsUtf8UnderAnFzfTempName()
    {
        string directory = NewDirectory();
        try
        {
            string path = new SystemTemporaryFileStore(directory).Create("é\n");

            StringAssert.StartsWith(Path.GetFileName(path), "fzf-temp-");
            Assert.AreEqual(directory, Path.GetDirectoryName(path));
            CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("é\n"), File.ReadAllBytes(path));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public void Create_NameTaken_TriesAnotherName()
    {
        string directory = NewDirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory, "fzf-temp-7"), "old");
            Queue<uint> numbers = new([7u, 8u]);

            string path = new SystemTemporaryFileStore(directory, numbers.Dequeue).Create("new");

            Assert.AreEqual(Path.Combine(directory, "fzf-temp-8"), path);
            Assert.AreEqual("old", File.ReadAllText(Path.Combine(directory, "fzf-temp-7")));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public void Create_EveryNameTaken_ReturnsEmpty()
    {
        string directory = NewDirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory, "fzf-temp-7"), "old");

            Assert.AreEqual(string.Empty, new SystemTemporaryFileStore(directory, () => 7u).Create("new"));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public void Create_MissingDirectory_ReturnsEmpty()
    {
        string directory = Path.Combine(Path.GetTempPath(), "snip-missing-" + Guid.NewGuid().ToString("N"));

        Assert.AreEqual(string.Empty, new SystemTemporaryFileStore(directory).Create("x"));
    }

    [TestMethod]
    public void Delete_File_RemovesIt()
    {
        string directory = NewDirectory();
        try
        {
            SystemTemporaryFileStore store = new(directory);
            string path = store.Create("x");

            store.Delete(path);

            Assert.IsFalse(File.Exists(path));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public void Delete_PathInMissingDirectory_IsIgnored()
    {
        string path = Path.Combine(Path.GetTempPath(), "snip-missing-" + Guid.NewGuid().ToString("N"), "fzf-temp-1");

        new SystemTemporaryFileStore().Delete(path);

        Assert.IsFalse(File.Exists(path));
    }

    [TestMethod]
    public void Create_WhereFileWritesAreRefused_WritesNothingAndReturnsEmpty()
    {
        string directory = NewDirectory();
        try
        {
            using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

            Assert.AreEqual(string.Empty, new SystemTemporaryFileStore(directory).Create("new"));
            Assert.IsEmpty(Directory.GetFiles(directory));
            Assert.IsNotNull(scope.FirstRefusal);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        SystemTemporaryFileStore store = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => new SystemTemporaryFileStore(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => store.Create(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => store.Delete(null!));
    }

    private static string NewDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), "snip-fzf-temp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }
}
