using System.ComponentModel;
using System.Runtime.Versioning;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.PseudoTerminal;

/// <summary>Drives <c>cmd.exe</c> in a real Windows pseudo-console through <see cref="ConPtySession"/>.</summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Windows)]
[SupportedOSPlatform("windows")]
[DoNotParallelize]
public sealed class ConPtySessionTests
{
    private static readonly TerminalSize Size = new(Columns: 40, Rows: 10);

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>Gets or sets the running test's context.</summary>
    public required TestContext TestContext { get; set; }

    [TestMethod]
    public async Task Send_KeysToAPromptingProgram_ReachItAndItsScreenAndExitCodeComeBack()
    {
        await using ConPtySession session = ConPtySession.Start(Cmd("echo %GREETING%& set /p line=ready& exit 7", ("GREETING", "hello")), Size);
        await WaitForAsync(session, "ready");
        session.Send("typed"u8);
        await WaitForAsync(session, "readytyped");
        session.Send("\r"u8);

        Assert.IsTrue(await session.WaitForExitAsync(Patience, TestContext.CancellationToken));
        PtyResult result = await session.CollectResultAsync([], wasKilled: false);

        Assert.AreEqual(7, result.ExitCode);
        Assert.AreEqual("hello", result.PrimaryFrame.RowText(0).TrimEnd());
        Assert.AreEqual("readytyped", result.PrimaryFrame.RowText(1).TrimEnd());
    }

    [TestMethod]
    public async Task WaitForScreenAsync_TextNeverAppears_FailsWithTheScreen()
    {
        await using ConPtySession session = ConPtySession.Start(Cmd("set /p line=shown"), Size);
        await WaitForAsync(session, "shown");

        TimeoutException failure = await Assert.ThrowsExactlyAsync<TimeoutException>(() =>
            session.WaitForScreenAsync(_ => false, "'absent'", TimeSpan.FromMilliseconds(100), TestContext.CancellationToken));

        Assert.Contains("'absent'", failure.Message);
        Assert.Contains("shown", failure.Message);
    }

    [TestMethod]
    public async Task DisposeAsync_ProgramStillRuns_EndsItAndWhatItStarted()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-conpty-");
        try
        {
            // The second cmd waits for a key and holds the file open until it ends.
            string held = Path.Combine(folder.FullName, "held");
            ConPtySession session = ConPtySession.Start(Cmd("echo started& cmd /q /c set /p line= > held", folder.FullName), Size);
            await using (session)
            {
                await WaitForAsync(session, "started");
                using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
                limit.CancelAfter(Patience);
                while (!File.Exists(held))
                {
                    await Task.Delay(10, limit.Token);
                }

                Assert.ThrowsExactly<IOException>(() => File.Open(held, FileMode.Open, FileAccess.ReadWrite, FileShare.None).Dispose());
            }

            File.Open(held, FileMode.Open, FileAccess.ReadWrite, FileShare.None).Dispose();
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void Start_ProgramDoesNotExist_Throws() => Assert.ThrowsExactly<Win32Exception>(() =>
        ConPtySession.Start(new ProcessCommand(Path.Combine(Path.GetTempPath(), "no-such-program.exe"), [], Path.GetTempPath()), Size));

    private static ProcessCommand Cmd(string script, params (string Name, string? Value)[] variables) => Cmd(script, Path.GetTempPath(), variables);

    private static ProcessCommand Cmd(string script, string folder, params (string Name, string? Value)[] variables) =>
        new(Path.Combine(Environment.SystemDirectory, "cmd.exe"), ["/d", "/q", "/c", script], folder)
        {
            Environment = variables.ToDictionary(variable => variable.Name, variable => variable.Value),
        };

    private Task WaitForAsync(ConPtySession session, string text) => session.WaitForScreenAsync(
        frame => Enumerable.Range(0, frame.Size.Rows).Any(row => frame.RowText(row).Contains(text, StringComparison.Ordinal)),
        $"'{text}'",
        Patience,
        TestContext.CancellationToken);
}
