using Snip.Conformance.PseudoTerminal;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Stops the pinned gdu 6.0.0 and <c>snip disk</c> with Ctrl+Z under a shell with job control, continues them, and compares the
/// terminal's modes each time the shell has the terminal with those before the program started (ADR-0312).
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class GduSuspendDifferentialTests
{
    // Each part tells the exit status the shell saw and the terminal's modes; a key typed at the prompt goes to the shell.
    private const string JobControlShell =
        """
        #!/bin/sh
        folder=$1; shift
        keep() { printf '%s\n' "$2" > "$folder/$1"; stty -a >> "$folder/$1"; }
        keep before 0
        set -m
        "$@"
        keep stopped-1 $?
        printf 'the shell waits, 1\n'; read -r typed
        fg > "$folder/job"
        keep stopped-2 $?
        printf 'the shell waits, 2\n'; read -r typed
        fg > "$folder/job"
        keep ended $?
        """;

    private const string StoppedByCtrlZ = "148\n";

    private static readonly byte[] EnterAlternateScreen = "\u001b[?1049h"u8.ToArray();

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task CtrlZ_UnderAJobControlShell_StopsAndGoesOnAsGdu()
    {
        await using GduLaunch launch = await GduLaunch.CreateAsync("printf t > marker.root; mkdir states", TestContext.CancellationToken);
        string states = Path.Combine(launch.TreePath, "states");
        string shell = Path.Combine(launch.TreePath, "job-control-shell");
        GduLaunch.WriteProgram(shell, JobControlShell);
        string[] wrapper = ["PATH=/usr/bin:/bin", shell, states];

        GduLaunchResult gdu = await launch.RunGduAsync([launch.TreePath], Script(), wrapper);
        string[] gduStates = ReadStates();
        GduLaunchResult snip = await launch.RunSnipAsync([launch.TreePath], Script(), wrapper);
        string[] snipStates = ReadStates();

        string modes = gduStates[0]["0\n".Length..];
        Assert.Contains(" icanon", modes);
        Assert.Contains(" echo ", modes);
        string[] expected = ["0\n" + modes, StoppedByCtrlZ + modes, StoppedByCtrlZ + modes, "0\n" + modes];
        Assert.AreSequenceEqual(expected, gduStates, "gdu");
        Assert.AreSequenceEqual(expected, snipStates, "snip");
        Assert.AreEqual(gdu.Terminal.PrimaryFrame.ToString(), snip.Terminal.PrimaryFrame.ToString(), "the screen left behind");

        string[] ReadStates() => [.. new[] { "before", "stopped-1", "stopped-2", "ended" }.Select(name => File.ReadAllText(Path.Combine(states, name)))];

        // The help opens at one key without Enter, so the program has the terminal in its own modes again.
        static PtyScript Script() => new PtyScript { ExitTimeout = GduLaunch.Patience }
            .WaitForText("marker.root", GduLaunch.Patience)
            .Press("ctrl-z")
            .WaitForText("the shell waits, 1", GduLaunch.Patience)
            .Press("enter")
            .WaitForOutput(EnterAlternateScreen, 2, "the UI again", GduLaunch.Patience)
            .WaitForText("marker.root", GduLaunch.Patience)
            .Type("?")
            .WaitForText("Quit gdu", GduLaunch.Patience)
            .Press("esc")
            .WaitForScreen(GduScreenText.Lacks("Quit gdu"), "the listing without the help", GduLaunch.Patience)
            .Press("ctrl-z")
            .WaitForText("the shell waits, 2", GduLaunch.Patience)
            .Press("enter")
            .WaitForOutput(EnterAlternateScreen, 3, "the UI again", GduLaunch.Patience)
            .WaitForText("marker.root", GduLaunch.Patience)
            .Type("q");
    }

    /// <summary>ADR-0312: without a shell that can continue the program the system ignores the stop; gdu then waits for ever.</summary>
    [TestMethod]
    public async Task CtrlZ_NoShellToContinueIt_OnlySnipGoesOn()
    {
        await using GduLaunch launch = await GduLaunch.CreateAsync("printf t > marker.root", TestContext.CancellationToken);

        GduLaunchResult gdu = await launch.RunGduAsync([launch.TreePath], new PtyScript { ExitTimeout = TimeSpan.FromSeconds(3) }
            .WaitForText("marker.root", GduLaunch.Patience).Press("ctrl-z").Type("q"));
        GduLaunchResult snip = await launch.RunSnipAsync([launch.TreePath], new PtyScript { ExitTimeout = GduLaunch.Patience }
            .WaitForText("marker.root", GduLaunch.Patience).Press("ctrl-z")
            .WaitForOutput(EnterAlternateScreen, 2, "the UI again", GduLaunch.Patience).WaitForText("marker.root", GduLaunch.Patience).Type("q"));

        Assert.IsTrue(gdu.Terminal.WasKilled);
        Assert.IsFalse(snip.Terminal.WasKilled);
        Assert.AreEqual(0, snip.Terminal.ExitCode);
    }
}
