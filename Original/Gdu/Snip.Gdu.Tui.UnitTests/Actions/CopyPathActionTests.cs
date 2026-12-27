using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Processes;

namespace Snip.Gdu.Tui.Actions;

[TestClass]
public sealed class CopyPathActionTests
{
    private const string Spaced = "/work/c/sub dir é";

    [TestMethod]
    public void YKey_OnAPathWithSpacesAndNonAsciiLetters_SendsItToTheProgramAndSaysSo()
    {
        SessionDriver driver = Showing(Spaced, "clip");

        driver.Type("y");

        (string how, ChildProcessRequest request) = Assert.ContainsSingle(driver.Fake.ChildProcesses.Requests);
        Assert.AreEqual("run", how);
        Assert.AreEqual("/found/clip", request.Program);
        Assert.IsEmpty(request.Arguments);
        Assert.AreEqual(Spaced, request.Input);
        Assert.IsTrue(request.DiscardsOutput);
        Assert.Contains(" Path copied to clipboard", driver.All());
    }

    [TestMethod]
    public void YKey_OnTheParentRow_CopiesTheParentsPath()
    {
        SessionDriver driver = Showing(Spaced, "clip");

        driver.Press(KeyKind.Right, KeyKind.Up).Type("y");

        Assert.AreEqual("/work/c", Assert.ContainsSingle(driver.Fake.ChildProcesses.Requests).Request.Input);
    }

    [TestMethod]
    public void YKey_OnTheParentRowBelowSeveralRoots_CopiesTheirNameAsListed()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t", "/work/u");
        driver.Fake.ChildProcesses.Programs["clip"] = "/found/clip";

        driver.Press(KeyKind.Right, KeyKind.Up, KeyKind.Up, KeyKind.Up, KeyKind.Up).Type("y");

        Assert.AreEqual("(multiple)", Assert.ContainsSingle(driver.Fake.ChildProcesses.Requests).Request.Input);
    }

    [TestMethod]
    public void YKey_InAnEmptyDirectoryAtTheTop_DoesNothing()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t/empty");

        driver.Type("y");

        Assert.IsEmpty(driver.Fake.ChildProcesses.Requests);
        Assert.DoesNotContain("clipboard", driver.All());
    }

    [TestMethod]
    public void YKey_BeforeThereIsAListing_DoesNothing()
    {
        SessionDriver driver = new();

        driver.Type("y");

        Assert.IsEmpty(driver.Fake.ChildProcesses.Requests);
    }

    [TestMethod]
    public void YKey_WithNoClipboardProgram_SaysThereIsNone()
    {
        SessionDriver driver = Showing(Spaced);

        driver.Type("y");

        Assert.IsEmpty(driver.Fake.ChildProcesses.Requests);
        Assert.Contains("Can't copy path to clipboard:", driver.All());
        Assert.Contains("no clipboard tool found", driver.All());
    }

    [TestMethod]
    public void YKey_WhenTheProgramFails_SaysHow()
    {
        SessionDriver driver = Showing(Spaced, "clip");
        driver.Fake.ChildProcesses.Result = new ChildProcessResult("exit status 3");

        driver.Type("y");

        Assert.Contains("running clipboard command:", driver.All());
        Assert.Contains("exit status 3", driver.All());
        Assert.DoesNotContain("Path copied", driver.All());
    }

    [TestMethod]
    [DataRow("/work/c/a\nrm -r x")]
    [DataRow("/work/c/a\rb")]
    [DataRow("/work/c/a\u001b[201~b")]
    [DataRow("/work/c/a\u009bb")]
    public void YKey_OnAPathWithControlCharacters_StartsNothing(string path)
    {
        SessionDriver driver = Showing(path, "clip");

        driver.Type("y");

        Assert.IsEmpty(driver.Fake.ChildProcesses.Requests);
        Assert.Contains("the path has control", driver.All());
    }

    [TestMethod]
    [DataRow("/work/c/--help")]
    [DataRow("/work/c/$(reboot); `id` & | > x")]
    public void YKey_OnAPathAShellWouldRead_SendsItOnStandardInputOnly(string path)
    {
        SessionDriver driver = Showing(path, "clip");

        driver.Type("y");

        ChildProcessRequest request = Assert.ContainsSingle(driver.Fake.ChildProcesses.Requests).Request;
        Assert.IsEmpty(request.Arguments);
        Assert.AreEqual(path, request.Input);
    }

    [TestMethod]
    [DataRow(false, "", "xclip,xsel,wl-copy", "/found/xclip -selection clipboard")]
    [DataRow(false, "", "xsel,wl-copy", "/found/xsel --clipboard --input")]
    [DataRow(false, "", "wl-copy", "/found/wl-copy")]
    [DataRow(false, "wayland-0", "xclip,xsel,wl-copy", "/found/wl-copy")]
    [DataRow(false, "wayland-0", "xclip,xsel", "/found/xclip -selection clipboard")]
    [DataRow(false, "", "pbcopy,clip", "")]
    [DataRow(true, "wayland-0", "xclip,pbcopy", "/found/pbcopy")]
    public void Run_OffWindows_StartsGdusFirstProgramThatPathHas(bool isMacOS, string waylandDisplay, string installed, string started)
    {
        SessionDriver driver = Showing(Spaced, installed.Split(','));
        driver.Fake.Variables["WAYLAND_DISPLAY"] = waylandDisplay;
        TuiSession session = new(new GduTuiOptions(), driver.Fake.Machine with { IsWindows = false }, _ => true);
        session.List(new TreeLoadResult(Tree(Spaced), null));

        new CopyPathAction(isMacOS).Run(session);

        Assert.AreEqual(started, string.Join(' ', driver.Fake.ChildProcesses.Requests.Select(made => string.Join(' ', made.Request.Arguments.Prepend(made.Request.Program)))));
    }

    // The top /work/c holds one directory, the path given, which is what the cursor is on.
    private static DiskItem Tree(string path)
    {
        FixtureTree disk = new();
        disk.Add("/work/c", ScanEntryKind.Directory, 0);
        disk.Add(path, ScanEntryKind.Directory, 0);
        return disk.ScanWith(IncludeEverythingScanFilter.Instance, "/work/c").Root!;
    }

    private static SessionDriver Showing(string path, params string[] programs)
    {
        SessionDriver driver = new();
        driver.Session.List(new TreeLoadResult(Tree(path), null));
        foreach (string program in programs)
        {
            driver.Fake.ChildProcesses.Programs[program] = "/found/" + program;
        }

        return driver;
    }
}
