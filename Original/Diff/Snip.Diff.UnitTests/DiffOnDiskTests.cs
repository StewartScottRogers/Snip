using Snip.Command.Abstractions;
using Snip.SideEffects;

namespace Snip.Diff;

[TestClass]
public sealed class DiffOnDiskTests
{
    [TestMethod]
    public void OnDisk_ReadsBothFilesAndDatesThem_WhileWritingIsRefused()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-diff-");
        try
        {
            string old = Path.Combine(directory.FullName, "old");
            string @new = Path.Combine(directory.FullName, "new");
            File.WriteAllBytes(old, [1, 0xFF, (byte)'\n']);
            File.WriteAllBytes(@new, [1, 0xFE, (byte)'\n']);
            File.SetLastWriteTimeUtc(old, DiffRun.Written);
            using MemoryStream bytes = new();
            using StreamWriter output = new(bytes);
            using StringWriter error = new();
            using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

            int exitCode = new DiffCommand().Run(new SnipInvocation(["-u", old, @new], TextReader.Null, output, error, CancellationToken.None));

            Assert.AreEqual(1, exitCode, error.ToString());
            Assert.IsNull(refusing.FirstRefusal);
            CollectionAssert.AreEqual(new byte[] { (byte)'-', 1, 0xFF, (byte)'\n', (byte)'+', 1, 0xFE, (byte)'\n' }, bytes.ToArray()[^8..]);
            Assert.AreEqual(2, directory.GetFiles().Length);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void OnDisk_ADirectoryIsSeenAsOne()
    {
        DiskDiffFileSystem disk = new();

        Assert.IsTrue(disk.IsDirectory(AppContext.BaseDirectory));
        Assert.IsTrue(disk.Exists(AppContext.BaseDirectory));
    }
}
