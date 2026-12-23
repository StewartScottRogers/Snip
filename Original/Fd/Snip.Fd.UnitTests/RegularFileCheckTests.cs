using System.IO.Pipes;
using System.Runtime.InteropServices;

namespace Snip.Fd;

[TestClass]
public sealed class RegularFileCheckTests
{
    private const int OwnerMayReadAndWrite = 0x180;

    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Path.Join(Path.GetTempPath(), "snip-fd-regular-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Join(root, "file"), "x");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    [DataRow("file", true)]
    [DataRow("../ROOT/file", true)]
    [DataRow("", false)]
    [DataRow("missing", false)]
    [DataRow("file/below", false)]
    [DataRow("a\0b", false)]
    public void LeadsToRegularFile_InADirectory_IsTrueForAFileOnly(string relativePath, bool expected)
    {
        string path = Path.Join(root, relativePath.Replace("ROOT", Path.GetFileName(root), StringComparison.Ordinal));

        Assert.AreEqual(expected, RegularFileCheck.LeadsToRegularFile(path));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void LeadsToRegularFile_WindowsNamedPipeOrDevice_IsFalse()
    {
        string name = "snip-fd-" + Guid.NewGuid().ToString("N");
        using NamedPipeServerStream pipe = new(name);

        Assert.IsFalse(RegularFileCheck.LeadsToRegularFile("//./pipe/" + name));
        Assert.IsFalse(RegularFileCheck.LeadsToRegularFile("//./NUL"));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void LeadsToRegularFile_UnixNamedPipeOrDeviceOrLinkToOne_IsFalse()
    {
        string pipe = Path.Join(root, "pipe");
        Assert.AreEqual(0, MakeNamedPipe(pipe, OwnerMayReadAndWrite));
        File.CreateSymbolicLink(Path.Join(root, "to-pipe"), "pipe");
        File.CreateSymbolicLink(Path.Join(root, "to-file"), "file");

        Assert.IsTrue(File.Exists(pipe), "File.Exists alone does not tell a named pipe from a file");
        Assert.IsFalse(RegularFileCheck.LeadsToRegularFile(pipe));
        Assert.IsFalse(RegularFileCheck.LeadsToRegularFile(Path.Join(root, "to-pipe")));
        Assert.IsFalse(RegularFileCheck.LeadsToRegularFile("/dev/zero"));
        Assert.IsFalse(RegularFileCheck.LeadsToRegularFile("/dev/null"));
        Assert.IsTrue(RegularFileCheck.LeadsToRegularFile(Path.Join(root, "to-file")));
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_MkFifo")]
    private static extern int MakeNamedPipe([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);
}
