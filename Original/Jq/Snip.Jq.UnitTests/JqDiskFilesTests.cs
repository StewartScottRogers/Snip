using System.Text;
using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Options;

namespace Snip.Jq;

[TestClass]
public sealed class JqDiskFilesTests
{
    private string directory = string.Empty;

    [TestInitialize]
    public void CreateDirectory()
    {
        directory = Directory.CreateTempSubdirectory("snip-jq-").FullName;
    }

    [TestCleanup]
    public void DeleteDirectory()
    {
        Directory.Delete(directory, recursive: true);
    }

    [TestMethod]
    public void Load_OnWindows_ReadsInTextMode()
    {
        string path = WriteFile("a.json", [(byte)'1', (byte)'\r', (byte)'\n', (byte)'2', 0x1A, (byte)'3']);

        JqModuleFileContent content = new JqDiskFiles(windows: true).Load(path);

        CollectionAssert.AreEqual("1\n2"u8.ToArray(), content.Bytes);
    }

    [TestMethod]
    public void Load_Elsewhere_ReadsTheBytesAsTheyAre()
    {
        string path = WriteFile("a.json", [(byte)'1', (byte)'\r', (byte)'\n']);

        JqModuleFileContent content = new JqDiskFiles(windows: false).Load(path);

        CollectionAssert.AreEqual("1\r\n"u8.ToArray(), content.Bytes);
    }

    [TestMethod]
    public void Load_MissingFile_IsNoSuchFileOrDirectory()
    {
        JqModuleFileContent content = new JqDiskFiles(windows: false).Load(Path.Combine(directory, "missing"));

        Assert.AreEqual("No such file or directory", content.OpenFailure);
    }

    [TestMethod]
    public void Load_EmptyPath_IsNoSuchFileOrDirectory()
    {
        JqModuleFileContent content = new JqDiskFiles(windows: false).Load(string.Empty);

        Assert.AreEqual("No such file or directory", content.OpenFailure);
    }

    [TestMethod]
    [DataRow(true, "Permission denied", "Permission denied")]
    [DataRow(false, "It's a directory", "Is a directory")]
    public void LoadAndReadInput_Directory_CannotBeOpened(bool windows, string loadReason, string inputReason)
    {
        JqDiskFiles files = new(windows);

        Assert.AreEqual(loadReason, files.Load(directory).OpenFailure);
        Assert.AreEqual(inputReason, files.ReadInput(directory).OpenFailure);
    }

    [TestMethod]
    public void ReadInput_File_ReadsIt()
    {
        string path = WriteFile("a.json", "1"u8.ToArray());

        Assert.AreEqual("1", Encoding.UTF8.GetString(new JqDiskFiles(windows: false).ReadInput(path).Bytes!));
    }

    [TestMethod]
    public void ModuleAndArgumentReads_ReadTheFile()
    {
        string path = WriteFile("a.jq", "def f: 1;"u8.ToArray());
        JqDiskFiles files = new(windows: false);

        Assert.AreEqual("def f: 1;", Encoding.UTF8.GetString(((IJqModuleFiles)files).Read(path).Bytes!));
        Assert.AreEqual("def f: 1;", Encoding.UTF8.GetString(((IJqArgumentFileReader)files).Read(path).Bytes!));
        Assert.AreEqual("No such file or directory", ((IJqArgumentFileReader)files).Read(path + "x").OpenFailure);
    }

    [TestMethod]
    public void Exists_FileAndDirectory_AreThere()
    {
        string path = WriteFile("a.jq", []);
        JqDiskFiles files = new(windows: false);

        Assert.IsTrue(files.Exists(path));
        Assert.IsTrue(files.Exists(directory));
        Assert.IsFalse(files.Exists(Path.Combine(directory, "missing")));
    }

    [TestMethod]
    public void ResolvePath_OnWindows_IsAbsoluteEvenWhenMissing()
    {
        string missing = Path.Combine(directory, "missing", "..", "x");

        Assert.AreEqual(Path.GetFullPath(missing), new JqDiskFiles(windows: true).ResolvePath(missing));
        Assert.AreEqual(string.Empty, new JqDiskFiles(windows: true).ResolvePath(string.Empty));
    }

    [TestMethod]
    public void ResolvePath_Elsewhere_ResolvesOnlyWhatExists()
    {
        string missing = Path.Combine(directory, "missing", "..", "x");
        string existing = Path.Combine(directory, ".", "a");
        Directory.CreateDirectory(existing);
        JqDiskFiles files = new(windows: false);

        Assert.AreEqual(missing, files.ResolvePath(missing));
        Assert.AreEqual(Path.GetFullPath(existing), files.ResolvePath(existing));
    }

    [TestMethod]
    public void Reason_OtherFailure_IsPermissionDenied()
    {
        Assert.AreEqual("Permission denied", JqDiskFiles.Reason(new UnauthorizedAccessException()));
        Assert.AreEqual("No such file or directory", JqDiskFiles.Reason(new DirectoryNotFoundException()));
        Assert.AreEqual("No such file or directory", JqDiskFiles.Reason(new FileNotFoundException()));
    }

    private string WriteFile(string name, byte[] bytes)
    {
        string path = Path.Combine(directory, name);
        File.WriteAllBytes(path, bytes);
        return path;
    }
}
