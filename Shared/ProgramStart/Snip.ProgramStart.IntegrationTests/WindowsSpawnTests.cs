using System.Text;
using Microsoft.Win32.SafeHandles;
using Snip.SideEffects;

namespace Snip.ProgramStart;

/// <summary>Real programs: PowerShell and <c>cmd.exe</c>, which every Windows has.</summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Windows)]
public sealed class WindowsSpawnTests
{
    private static readonly string CommandInterpreter = Path.Combine(Environment.SystemDirectory, "cmd.exe");

    private static readonly string PowerShell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");

    // Each on one line: PowerShell reads its own arguments as the C runtime does, and says in Base64 what it got.
    private const string SayArguments =
        "[Environment]::GetCommandLineArgs() | ForEach-Object { [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($_)) }";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task Start_GivesTheProgramTheNameAndHostileArgumentsAsTheyAre()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip spawn ");
        try
        {
            string script = Path.Combine(directory.FullName, "say.ps1");
            await File.WriteAllTextAsync(script, SayArguments, TestContext.CancellationToken);
            string[] arguments =
            [
                "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script, "a b", "", "a\"b", @"a\""b", @"end\", @"end \", "\" & calc & \"",
                "%PATH%", "a&b|c>d^e", "line\nbreak", "tab\there",
            ];

            (int exitCode, string output) = await RunAsync(new WindowsSpawnRequest(PowerShell, WindowsSpawnTexts.CommandLineOf("another name", arguments)));

            Assert.AreEqual(0, exitCode);
            string[] got = [.. output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => Encoding.UTF8.GetString(Convert.FromBase64String(line.Trim())))];
            CollectionAssert.AreEqual(arguments.Prepend("another name").ToArray(), got);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public async Task Start_ABatchFileWithHostileArguments_RunsNothingInThem()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip spawn ");
        try
        {
            string batch = Path.Combine(directory.FullName, "say.cmd");
            await File.WriteAllTextAsync(batch, "@echo off\r\necho ran\r\n", TestContext.CancellationToken);
            string[] arguments = ["a&echo x>made1", "\"&echo x>made2", "%COMSPEC%", "a^\"&echo x>made3&", "|echo x>made4", @"end\"];
            string line = RustBatchFileCommandLine.ArgumentsFor(batch, arguments)!;

            (int exitCode, string output) = await RunAsync(
                new WindowsSpawnRequest(CommandInterpreter, "cmd.exe " + line) { WorkingDirectory = directory.FullName });

            Assert.AreEqual(0, exitCode);
            Assert.AreEqual("ran", output.Trim());
            CollectionAssert.AreEqual(new[] { batch }, Directory.GetFiles(directory.FullName));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public async Task Start_WithAVariableAndInput_GivesBothToTheProgram()
    {
        WindowsSpawnRequest request = new(CommandInterpreter, "cmd /d /v:ON /c set /p line=& echo !line! !SNIP_ADDED!")
        {
            AddedVariables = new Dictionary<string, string> { ["SNIP_ADDED"] = "added" },
            RedirectsInput = true,
        };

        (int exitCode, string output) = await RunAsync(request, "typed\r\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("typed added", output.Trim());
    }

    [TestMethod]
    public void Start_AFileThatIsNotThere_ThrowsTheSystemsError()
    {
        string missing = Path.Combine(Path.GetTempPath(), "snip-no-such-program-4e1f.exe");

        System.ComponentModel.Win32Exception error = Assert.ThrowsExactly<System.ComponentModel.Win32Exception>(
            () => WindowsSpawn.Start(new WindowsSpawnRequest(missing, "\"tool\"") { RedirectsOutput = true }));

        Assert.AreEqual(2, error.NativeErrorCode);
    }

    [TestMethod]
    public void Start_WhereProgramsAreRefused_RunsNothing()
    {
        string marker = Path.Combine(Path.GetTempPath(), $"snip-spawn-{Guid.NewGuid():N}");
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(
            () => WindowsSpawn.Start(new WindowsSpawnRequest(CommandInterpreter, $"cmd /c echo x>\"{marker}\"")));

        Assert.IsFalse(File.Exists(marker));
    }

    [TestMethod]
    public void Start_AVariableWithANul_StartsNothing()
    {
        WindowsSpawnRequest request = new(CommandInterpreter, "cmd /c exit")
        {
            AddedVariables = new Dictionary<string, string> { ["SNIP_A"] = "a\0SNIP_B=b" },
        };

        Assert.ThrowsExactly<ArgumentException>(() => WindowsSpawn.Start(request));
    }

    [TestMethod]
    public async Task Start_WithHandlesForItsStreams_GivesThemToTheProgram()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip spawn ");
        try
        {
            string written = Path.Combine(directory.FullName, "out.txt");
            using (SafeFileHandle nowhere = File.OpenHandle("NUL", FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
            using (SafeFileHandle file = File.OpenHandle(written, FileMode.CreateNew, FileAccess.Write))
            using (SpawnedProgram program = WindowsSpawn.Start(
                new WindowsSpawnRequest(CommandInterpreter, "cmd /d /c set /p line=& echo said") { Streams = [nowhere, file, nowhere] }))
            {
                await program.Running.WaitForExitAsync(TestContext.CancellationToken);
            }

            Assert.AreEqual("said", (await File.ReadAllTextAsync(written, TestContext.CancellationToken)).Trim());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private async Task<(int ExitCode, string Output)> RunAsync(WindowsSpawnRequest request, string? input = null)
    {
        using SpawnedProgram program = WindowsSpawn.Start(request with { RedirectsOutput = true });
        if (input is not null)
        {
            await program.Input!.WriteAsync(Encoding.UTF8.GetBytes(input), TestContext.CancellationToken);
            program.Input.Dispose();
        }

        using StreamReader reader = new(program.Output!, Encoding.UTF8);
        string output = await reader.ReadToEndAsync(TestContext.CancellationToken);
        await program.Running.WaitForExitAsync(TestContext.CancellationToken);
        return (program.Running.ExitCode, output);
    }
}
