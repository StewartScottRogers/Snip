namespace Snip.Gdu;

/// <summary><c>snip disk</c> with a named pipe, socket or device as its only root, as measured with gdu 6.0.0 on Linux: a directory that cannot be read, which <c>-o</c> refuses.</summary>
[TestClass]
public sealed class GduPipeRootTests : IDisposable
{
    private const string Warning = "gdu: cannot read directory '/work/pipe': Not a directory\n";
    private const string ExportRefusal = "Error: scanning dir: exporting a file is not supported: /work/pipe\n";

    private readonly GduTestMachine _machine = new();
    private readonly string _directory = Directory.CreateTempSubdirectory("snip-gdu-pipe-").FullName;

    public GduPipeRootTests() => _machine.Disk.AddPipeSocketOrDevice("/work/pipe");

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    [DataRow("", "-np")]
    [DataRow("", "-np", "-t", "5")]
    [DataRow("", "-np", "--until", "2019-01-01")]
    [DataRow("    512 B /work/pipe\n", "-npa", "--depth", "2")]
    [DataRow("    512 B pipe\n", "-npas")]
    public void Run_PipeRoot_ListsADirectoryThatCannotBeRead(string expected, params string[] options) =>
        Assert.AreEqual((0, expected, Warning), _machine.Run([.. options, "pipe"]));

    [TestMethod]
    public void Run_PipeRootWithOutputFile_IsRefusedAndLeavesTheFilesAsTheyAre()
    {
        string existing = Path.Join(_directory, "existing.json");
        File.WriteAllText(existing, "kept");

        Assert.AreEqual((1, string.Empty, ExportRefusal), _machine.Run("-np", "-o", existing, "pipe"));
        Assert.AreEqual((1, string.Empty, ExportRefusal), _machine.Run("-np", "-o", Path.Join(_directory, "new.json"), "pipe"));

        Assert.AreEqual(existing, Directory.GetFileSystemEntries(_directory).Single());
        Assert.AreEqual("kept", File.ReadAllText(existing));
    }

    [TestMethod]
    public void Run_UnreadableDirectoryRootWithOutputFile_IsExported()
    {
        _machine.Disk.AddDirectory("/work/closed").MakeUnreadable("/work/closed", "permission denied");

        (int exitCode, string output, _) = _machine.Run("-np", "-o", "-", "closed");

        Assert.AreEqual(0, exitCode);
        StringAssert.Contains(output, "\"name\":\"/work/closed\"");
    }

    // As in gdu, what the database holds is exported whatever it was.
    [TestMethod]
    public void Run_StoredScanOfAPipe_IsExported()
    {
        string database = Path.Join(_directory, "x.sqlite");
        Assert.AreEqual((0, string.Empty, Warning), _machine.Run("-np", "--db", database, "pipe"));

        (int exitCode, string output, _) = _machine.Run("-np", "--db", database, "-r", "-o", "-", "pipe");

        Assert.AreEqual(0, exitCode);
        StringAssert.Contains(output, "\"name\":\"/work/pipe\"");
    }
}
