using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Actions.Launching;

[TestClass]
public sealed class SpawnShellActionTests
{
    private readonly SpawnShellAction action = new();

    [TestMethod]
    [DataRow(false, "SHELL", "/bin/zsh")]
    [DataRow(true, "COMSPEC", @"C:\Windows\System32\cmd.exe")]
    public void Run_InADirectory_RunsTheShellThereOnTheTerminalWithoutArguments(bool isWindows, string variable, string shell)
    {
        LaunchingSession session = new LaunchingSession(isWindows).Showing("/work/t");
        session.Fake.Variables[variable] = shell;

        session.Press(new KeyPress(KeyKind.Down)).Press(new KeyPress(KeyKind.Enter)).Run(action);

        Assert.AreSequenceEqual(["/work/t/a"], session.Fake.WorkingDirectories);
        (string how, Processes.ChildProcessRequest request) = Assert.ContainsSingle(session.Started);
        Assert.AreEqual("on terminal", how);
        Assert.AreEqual(shell, request.Program);
        Assert.IsEmpty(request.Arguments);
        Assert.IsTrue(session.WasTerminalLentToChild);
        Assert.IsFalse(session.IsTerminalLent);
    }

    [TestMethod]
    public void Run_ThenTheUiEnds_MovesBackToTheStartDirectory()
    {
        LaunchingSession session = new LaunchingSession(isWindows: false).Showing("/work/t").Run(action);

        session.Session.Finish();

        Assert.AreSequenceEqual(["/work/t", "/start"], session.Fake.WorkingDirectories);
    }

    [TestMethod]
    public void Run_LaunchingDisabled_SaysSoAndStartsNothing()
    {
        LaunchingSession session = new LaunchingSession(isWindows: false, new GduTuiOptions { LaunchingIsDisabled = true }).Showing("/work/t").Run(action);

        Assert.StartsWith("Shell spawning is disabled!", session.Shown());
        AssertNothingRan(session);
        Assert.IsEmpty(session.Fake.WorkingDirectories);
    }

    [TestMethod]
    public void Run_OverSeveralRoots_SaysSoAndStartsNothing()
    {
        LaunchingSession session = new LaunchingSession(isWindows: false).Showing("/work/t", "/work/u").Run(action);

        Assert.StartsWith("Shell cannot be spawned at the virtual top level directory", session.Shown());
        AssertNothingRan(session);
    }

    [TestMethod]
    public void Run_WithNothingListed_DoesNothing() => AssertNothingRan(new LaunchingSession(isWindows: false).Run(action));

    [TestMethod]
    public void Run_DirectoryGone_ShowsWhyAndStartsNothing()
    {
        LaunchingSession session = new(isWindows: false);
        session.Fake.ClosedDirectory = "/work/t";

        session.Showing("/work/t").Run(action);

        Assert.Contains("Error changing directory: closed", session.Shown());
        AssertNothingRan(session);
    }

    [TestMethod]
    public void Run_ShellFails_ShowsWhyOnceTheTerminalIsBack()
    {
        LaunchingSession session = new LaunchingSession(isWindows: false).Showing("/work/t");
        session.Fake.ChildProcesses.Result = new("exit status 3");

        session.Run(action);

        Assert.Contains("Error executing shell: exit status 3", session.Shown());
        Assert.IsFalse(session.IsTerminalLent);
    }

    [TestMethod]
    public void Run_RelativeShell_IsRefusedWithoutGivingTheTerminalBack()
    {
        LaunchingSession session = new LaunchingSession(isWindows: false, new GduTuiOptions { Shell = "./sh" }).Showing("/work/t").Run(action);

        Assert.Contains("Error executing shell: exec: \"./sh\": cannot run executable found relative to current directory", session.Shown());
        AssertNothingRan(session);
    }

    private static void AssertNothingRan(LaunchingSession session)
    {
        Assert.IsEmpty(session.Started);
        Assert.AreEqual(0, session.TimesLent);
    }
}
