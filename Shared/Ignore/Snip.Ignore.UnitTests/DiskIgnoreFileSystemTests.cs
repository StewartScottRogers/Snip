using System.IO.Pipes;
using System.Runtime.InteropServices;

namespace Snip.Ignore;

[TestClass]
public sealed class DiskIgnoreFileSystemTests
{
    private const int OwnerMayReadAndWrite = 0x180;

    private readonly DiskIgnoreFileSystem disk = new();
    private string root = string.Empty;

    [TestInitialize]
    public void CreateDirectory() => root = Directory.CreateTempSubdirectory("snip-ignore-").FullName;

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(root, recursive: true);

    [TestMethod]
    public void ReadFileAndExists_OverATemporaryDirectory_TellFilesDirectoriesAndNothingApart()
    {
        string file = Path.Join(root, "file");
        string missing = Path.Join(root, "missing");
        File.WriteAllBytes(file, [1, 2]);

        CollectionAssert.AreEqual(new byte[] { 1, 2 }, disk.ReadFile(file));
        CollectionAssert.AreEqual(new byte[] { 1, 2 }, disk.ReadNamedFile(file));
        Assert.IsNull(disk.ReadFile(root));
        Assert.IsNull(disk.ReadNamedFile(root));
        Assert.IsNull(disk.ReadFile(missing));
        Assert.IsNull(disk.ReadNamedFile(missing));
        Assert.IsTrue(disk.Exists(file));
        Assert.IsTrue(disk.Exists(root));
        Assert.IsFalse(disk.Exists(missing));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [OSCondition(OperatingSystems.Windows)]
    public void ReadFile_WindowsNamedPipe_IsPassedOver()
    {
        string name = "snip-ignore-" + Guid.NewGuid().ToString("N");
        using NamedPipeServerStream first = new(name, PipeDirection.InOut, 4);
        using NamedPipeServerStream second = new(name, PipeDirection.InOut, 4);
        using NamedPipeServerStream third = new(name, PipeDirection.InOut, 4);

        Assert.IsNull(disk.ReadFile("//./pipe/" + name));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [OSCondition(OperatingSystems.Windows)]
    public async Task ReadNamedFile_WindowsNamedPipe_IsReadUntilItIsClosed()
    {
        string name = "snip-ignore-" + Guid.NewGuid().ToString("N");
        using NamedPipeServerStream looked = new(name, PipeDirection.Out, 2);
        using NamedPipeServerStream read = new(name, PipeDirection.Out, 2);
        Task writing = Task.WhenAll(WriteAndCloseAsync(looked), WriteAndCloseAsync(read));

        byte[]? content = disk.ReadNamedFile("//./pipe/" + name);
        looked.Dispose();

        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, content);
        _ = writing.ContinueWith(task => task.Exception, TaskScheduler.Default);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void ReadFile_UnixNamedPipeOrDeviceOrLinkToOne_IsPassedOver()
    {
        string pipe = Path.Join(root, "pipe");
        Assert.AreEqual(0, MakeNamedPipe(pipe, OwnerMayReadAndWrite));
        File.WriteAllBytes(Path.Join(root, "file"), [1]);
        File.CreateSymbolicLink(Path.Join(root, "to-pipe"), "pipe");
        File.CreateSymbolicLink(Path.Join(root, "to-zero"), "/dev/zero");
        File.CreateSymbolicLink(Path.Join(root, "to-itself"), "to-itself");
        File.CreateSymbolicLink(Path.Join(root, "to-file"), "file");

        foreach (string path in new[] { pipe, "/dev/zero", "/dev/null", Path.Join(root, "to-pipe"), Path.Join(root, "to-zero"), Path.Join(root, "to-itself") })
        {
            Assert.IsNull(disk.ReadFile(path), path);
        }

        CollectionAssert.AreEqual(new byte[] { 1 }, disk.ReadFile(Path.Join(root, "to-file")));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task ReadNamedFile_UnixNamedPipe_IsReadAndAnEndlessDeviceIsAnError()
    {
        string pipe = Path.Join(root, "pipe");
        Assert.AreEqual(0, MakeNamedPipe(pipe, OwnerMayReadAndWrite));
        Task writing = Task.Run(() => File.WriteAllBytes(pipe, [1, 2, 3]));

        byte[]? content = disk.ReadNamedFile(pipe);
        await writing;

        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, content);
        CollectionAssert.AreEqual(Array.Empty<byte>(), disk.ReadNamedFile("/dev/null"));
        Assert.ThrowsExactly<IOException>(() => disk.ReadNamedFile("/dev/zero"));
    }

    private static async Task WriteAndCloseAsync(NamedPipeServerStream pipe)
    {
        await pipe.WaitForConnectionAsync();
        await pipe.WriteAsync(new byte[] { 1, 2, 3 });
        pipe.Dispose();
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_MkFifo")]
    private static extern int MakeNamedPipe([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);
}
