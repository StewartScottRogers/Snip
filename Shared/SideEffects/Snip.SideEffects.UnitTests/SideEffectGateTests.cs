using System.ComponentModel;
using System.Diagnostics;

namespace Snip.SideEffects;

[TestClass]
public sealed class SideEffectGateTests
{
    private static readonly FileStreamOptions Create = new() { Mode = FileMode.Create, Access = FileAccess.Write };

    private readonly string directory = Directory.CreateTempSubdirectory("snip-side-effects-").FullName;

    public required TestContext TestContext { get; set; }

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(directory, recursive: true);

    [TestMethod]
    public void OpenGate_WritesMovesAndDeletesFiles()
    {
        SideEffectGate gate = new();
        string first = PathOf("first");
        string second = PathOf("second");

        using (FileStream file = gate.OpenFile(first, Create))
        {
            file.WriteByte(1);
        }

        gate.MoveFile(first, second, replaceExisting: false);
        bool moved = !File.Exists(first) && File.Exists(second);
        gate.DeleteFile(second);

        Assert.IsTrue(moved);
        Assert.IsFalse(File.Exists(second));
    }

    // No child process: a program that does not exist shows that the start was tried.
    [TestMethod]
    public void Start_OpenGate_TriesToStartTheProgram()
    {
        using Process process = ProcessFor(PathOf("missing-program"));

        Assert.ThrowsExactly<Win32Exception>(() => new SideEffectGate().Start(process));
    }

    [TestMethod]
    public void Start_ClosedGate_IsRefusedBeforeTheProgramIsLookedFor()
    {
        using Process process = ProcessFor("missing-program");

        SideEffectRefusedException refused = Assert.ThrowsExactly<SideEffectRefusedException>(() => ClosedGate().Start(process));

        Assert.AreEqual("refused to start the program \"missing-program\"", refused.Message);
    }

    [TestMethod]
    [DataRow(FileMode.Create, FileAccess.Write, FileOptions.None)]
    [DataRow(FileMode.Append, FileAccess.Write, FileOptions.None)]
    [DataRow(FileMode.Open, FileAccess.ReadWrite, FileOptions.None)]
    [DataRow(FileMode.Open, FileAccess.Read, FileOptions.DeleteOnClose)]
    [DataRow(FileMode.OpenOrCreate, FileAccess.Read, FileOptions.None)]
    public void OpenFile_ClosedGateAndAnOpeningThatCouldChangeTheFile_IsRefusedAndLeavesTheFile(FileMode mode, FileAccess access, FileOptions fileOptions)
    {
        string path = WriteFile("kept", "text");

        SideEffectRefusedException refused = Assert.ThrowsExactly<SideEffectRefusedException>(
            () => ClosedGate().OpenFile(path, new FileStreamOptions { Mode = mode, Access = access, Options = fileOptions }));

        Assert.AreEqual($"refused to write the file \"{path}\"", refused.Message);
        Assert.AreEqual("text", File.ReadAllText(path));
    }

    [TestMethod]
    public void OpenFile_ClosedGateAndANewFile_CreatesNothing()
    {
        Assert.ThrowsExactly<SideEffectRefusedException>(() => ClosedGate().OpenFile(PathOf("new"), Create));

        Assert.IsEmpty(Directory.GetFileSystemEntries(directory));
    }

    [TestMethod]
    public void OpenFile_ClosedGateAndAnExistingFileToRead_IsOpened()
    {
        string path = WriteFile("read", "a");

        using FileStream file = ClosedGate().OpenFile(path, new FileStreamOptions { Mode = FileMode.Open, Access = FileAccess.Read });

        Assert.AreEqual('a', file.ReadByte());
    }

    [TestMethod]
    public void MoveFileAndDeleteFile_ClosedGate_AreRefusedAndLeaveTheFile()
    {
        string path = WriteFile("kept", "text");

        Assert.ThrowsExactly<SideEffectRefusedException>(() => ClosedGate().MoveFile(path, PathOf("moved"), replaceExisting: true));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => ClosedGate().DeleteFile(path));

        Assert.AreEqual(path, Assert.ContainsSingle(Directory.GetFileSystemEntries(directory)));
    }

    // Two calls run side by side in the MCP server: each sees its own refusals, from whichever of its tasks they came.
    [TestMethod]
    public async Task CollectRefusals_TwoCallsAtOnce_EachHasOnlyItsOwnThoughTheCallSwallowedThem()
    {
        SideEffectGate gate = ClosedGate();

        IReadOnlyCollection<string>[] refusals = await Task.WhenAll(CollectAsync(gate, "a"), CollectAsync(gate, "b"));

        Assert.AreEqual("refused to write the file \"a\"", Assert.ContainsSingle(refusals[0]));
        Assert.AreEqual("refused to write the file \"b\"", Assert.ContainsSingle(refusals[1]));
    }

    [TestMethod]
    public void ForThisProcess_NotClosed_RefusesNothing()
    {
        IReadOnlyCollection<string> refusals = SideEffectGate.ForThisProcess.CollectRefusals();

        SideEffectGate.ForThisProcess.ThrowIfFileChangeRefused("a");
        SideEffectGate.ForThisProcess.ThrowIfProgramRefused("a");

        Assert.IsEmpty(refusals);
    }

    private static SideEffectGate ClosedGate()
    {
        SideEffectGate gate = new();
        gate.Close();
        return gate;
    }

    private static Process ProcessFor(string program) => new() { StartInfo = new ProcessStartInfo(program) { UseShellExecute = false } };

    private Task<IReadOnlyCollection<string>> CollectAsync(SideEffectGate gate, string path) => Task.Run(
        async () =>
        {
            IReadOnlyCollection<string> refusals = gate.CollectRefusals();
            await Task.Run(() => Assert.ThrowsExactly<SideEffectRefusedException>(() => gate.DeleteFile(path)), TestContext.CancellationToken);
            return refusals;
        },
        TestContext.CancellationToken);

    private string PathOf(string name) => Path.Join(directory, name);

    private string WriteFile(string name, string text)
    {
        string path = PathOf(name);
        File.WriteAllText(path, text);
        return path;
    }
}
