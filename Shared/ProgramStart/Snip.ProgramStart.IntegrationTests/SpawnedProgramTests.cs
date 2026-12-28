using System.Text;
using Snip.SideEffects;

namespace Snip.ProgramStart;

[TestClass]
[TestCategory("Integration")]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class SpawnedProgramTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task Start_WithPipes_GivesTheNameAskedForAndCarriesInputOutputAndTheExitCode()
    {
        using SpawnedProgram program = Start(["another name", "-c", "printf %s \"$0 \"; cat; echo err >&2; exit 3"]);

        await program.Input!.WriteAsync("in"u8.ToArray(), TestContext.CancellationToken);
        program.Input.Dispose();
        using StreamReader output = new(program.Output!, Encoding.UTF8);
        using StreamReader error = new(program.Error!, Encoding.UTF8);

        Assert.AreEqual("another name in", await output.ReadToEndAsync(TestContext.CancellationToken));
        Assert.AreEqual("err\n", await error.ReadToEndAsync(TestContext.CancellationToken));
        await program.Running.WaitForExitAsync(TestContext.CancellationToken);
        Assert.AreEqual(3, program.Running.ExitCode);
    }

    [TestMethod]
    public void KillTree_EndsTheProgram_AndDoesNothingOnceItIsGone()
    {
        using SpawnedProgram program = Start(["sh", "-c", "exec sleep 600"]);

        program.Running.KillTree();
        program.Running.WaitForExit();
        program.Running.KillTree();

        Assert.AreEqual(128 + 9, program.Running.ExitCode);
    }

    [TestMethod]
    public void Start_OfAMissingFile_ThrowsTheSystemsError()
    {
        System.ComponentModel.Win32Exception exception = Assert.ThrowsExactly<System.ComponentModel.Win32Exception>(
            () => SpawnedProgram.Start(new PreparedStart(new UnixSpawnRequest("/nowhere/at/all", ["all"], []), null)));

        Assert.AreEqual(2, exception.NativeErrorCode);
    }

    [TestMethod]
    public void Start_ThroughTheShellInItsDirectory_RunsThereWithTheBytesAsTheyAre()
    {
        UnixSpawnRequest request = new("/bin/sh", ["sh", "-c", "pwd; printf %s \"$1\" | od -An -tx1 | tr -d ' \\n'", "-", "a\udcff"], UnixSpawnRequest.VariablesOfThisProcess())
        {
            WorkingDirectory = "/usr",
            RedirectsOutput = true,
        };
        using SpawnedProgram program = SpawnedProgram.Start(new PreparedStart(request.ThroughShellInItsDirectory(), null));
        using StreamReader output = new(program.Output!, Encoding.UTF8);

        Assert.AreEqual("/usr\n61ff", output.ReadToEnd());
    }

    [TestMethod]
    public void Start_WhereProgramsAreRefused_LeavesNothingBehind()
    {
        string made = Path.Join(Path.GetTempPath(), Path.GetRandomFileName());
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => Start(["sh", "-c", ": >\"$1\"", "-", made]));

        Assert.IsFalse(File.Exists(made));
    }

    private static SpawnedProgram Start(string[] arguments) => SpawnedProgram.Start(new PreparedStart(
        new UnixSpawnRequest("/bin/sh", arguments, UnixSpawnRequest.VariablesOfThisProcess()) { RedirectsInput = true, RedirectsOutput = true, RedirectsError = true },
        null));
}
