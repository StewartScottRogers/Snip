using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Processes;

namespace Snip.Gdu.Tui.Actions.Launching;

[TestClass]
public sealed class OpenItemActionTests
{
    [TestMethod]
    [DataRow(true, false, "explorer")]
    [DataRow(false, true, "open")]
    [DataRow(false, false, "xdg-open")]
    public void OpenerFor_EachSystem_IsGdus(bool isWindows, bool isMacOS, string expected) =>
        Assert.AreEqual(expected, OpenItemAction.OpenerFor(isWindows, isMacOS));

    [TestMethod]
    [DataRow("a b")]
    [DataRow("q'\"q")]
    [DataRow("a&b|c;d$(touch x)`id`%PATH%")]
    [DataRow("new\nline")]
    [DataRow("-rf")]
    [DataRow("--help")]
    public void Run_AnyNameOffWindows_IsOneArgumentThatStartsWithASlash(string name) =>
        AssertOpens(new LaunchingSession(isWindows: false).ShowingExport("/work", name), "xdg-open", $"/work/{name}");

    [TestMethod]
    [DataRow("a b")]
    [DataRow("a&b;$(x)`y`%PATH%^,c")]
    [DataRow("-n")]
    [DataRow("run.exe")]
    [DataRow("run.cmd")]
    public void Run_AnyNameOnWindows_IsOneArgumentThatStartsWithTheDrive(string name) =>
        AssertOpens(new LaunchingSession(isWindows: true).ShowingExport(@"C:\work", name), "explorer", $@"C:\work\{name}");

    [TestMethod]
    public void Run_NameThatIsNotUtf8_KeepsTheTextOfItsBytes()
    {
        FixtureTree files = new();
        files.Add("/work/n", ScanEntryKind.Directory, 0);
        files.Add("/work/n/bad\udcff", ScanEntryKind.RegularFile, 1);
        LaunchingSession session = new(isWindows: false);
        session.Session.List(new TreeLoadResult(files.ScanWith(IncludeEverythingScanFilter.Instance, "/work/n").Root, null));

        AssertOpens(session, "xdg-open", "/work/n/bad\udcff");
    }

    [TestMethod]
    [DataRow(false, "-h", "-h/f")]
    [DataRow(false, "rel", "rel/f")]
    [DataRow(false, "https://example.invalid", "https://example.invalid/f")]
    [DataRow(true, "/select,x", @"\select,x\f")]
    [DataRow(true, "C:x", @"C:x\f")]
    [DataRow(true, "shell:startup", @"shell:startup\f")]
    public void Run_ExportWhoseRootIsNotAbsolute_IsRefused(bool isWindows, string root, string path)
    {
        LaunchingSession session = new LaunchingSession(isWindows).ShowingExport(root, "f").Run(ActionFor(isWindows));

        Assert.Contains($"Error opening: {path}: not an absolute path", session.Shown());
        Assert.IsEmpty(session.Started);
    }

    [TestMethod]
    public void Run_ExportWithAQuoteOnWindows_IsRefused()
    {
        LaunchingSession session = new LaunchingSession(isWindows: true).ShowingExport(@"C:\work", "a\" b").Run(ActionFor(isWindows: true));

        Assert.Contains("not a Windows path", session.Shown());
        Assert.IsEmpty(session.Started);
    }

    [TestMethod]
    [DataRow(@"D:\tools\explorer.cmd", false)]
    [DataRow(@"D:\tools\explorer.BAT", false)]
    [DataRow(@"C:\Windows\explorer.exe", true)]
    public void Run_OnWindows_NeverGivesThePathToABatchFile(string found, bool isStarted)
    {
        LaunchingSession session = new LaunchingSession(isWindows: true).ShowingExport(@"C:\work", "f&g");
        session.Fake.ChildProcesses.Programs["explorer"] = found;

        session.Run(ActionFor(isWindows: true));

        Assert.HasCount(isStarted ? 1 : 0, session.Started);
        Assert.AreEqual(!isStarted, session.Shown().Contains("Error opening: ", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Run_LaunchingDisabled_SaysSoAndStartsNothing()
    {
        LaunchingSession session = new LaunchingSession(isWindows: false, new GduTuiOptions { LaunchingIsDisabled = true }).Showing("/work/t").Run(ActionFor(isWindows: false));

        Assert.StartsWith("Opening items is disabled!", session.Shown());
        Assert.IsEmpty(session.Started);
    }

    [TestMethod]
    public void Run_WithNoItemSelected_DoesNothing() =>
        Assert.IsEmpty(new LaunchingSession(isWindows: false).Run(ActionFor(isWindows: false)).Started);

    [TestMethod]
    public void Run_ProgramMissing_ShowsWhy()
    {
        LaunchingSession session = new LaunchingSession(isWindows: false).Showing("/work/t");
        session.Fake.ChildProcesses.Result = new("exec: \"xdg-open\": executable file not found in $PATH");

        session.Run(ActionFor(isWindows: false));

        Assert.Contains("Error opening: exec: \"xdg-open\": executable file not found in $PATH", session.Shown());
    }

    private static OpenItemAction ActionFor(bool isWindows) => new(OpenItemAction.OpenerFor(isWindows, isMacOS: false));

    private static void AssertOpens(LaunchingSession session, string program, string path)
    {
        session.Run(ActionFor(session.Session.Machine.IsWindows));

        (string how, ChildProcessRequest request) = Assert.ContainsSingle(session.Started);
        Assert.AreEqual("start", how);
        Assert.AreEqual(program, request.Program);
        Assert.AreSequenceEqual([path], request.Arguments);
        Assert.AreEqual(0, session.TimesLent);
    }
}
