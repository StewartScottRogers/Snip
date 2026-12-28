using Snip.Gdu.Tui.Actions.Deletion;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Processes;
using Snip.SideEffects;

namespace Snip.Gdu.Tui.Actions.Trash;

[TestClass]
public sealed class TrashKeyTests
{
    private readonly FakeDeletionFiles files = new();
    private readonly FakeTrashFiles desktop = new();

    [TestMethod]
    public void Find_D_IsPorted() => Assert.IsInstanceOfType<DeletionAction>(KeyActionCatalogue.Find('D'));

    [TestMethod]
    public void Run_TrashCommand_GivesItThePathAsAParameterAndInTheVariable()
    {
        SessionDriver driver = Showing("trash-put --trash-dir ~/t");
        driver.Fake.ChildProcesses.OnRequest = () => files.Entries.Remove("/work/t/big.bin");

        Press(driver);
        string question = driver.All(rows: 16);
        driver.Type("l").Press(KeyKind.Enter);
        string during = driver.All(rows: 16);
        driver.FinishWork();

        Assert.Contains("Are you sure you want to move to trash", question);
        Assert.Contains("\"big.bin\"?", question);
        Assert.Contains("Moving To Trash big.bin...", during);
        (string how, ChildProcessRequest request) = driver.Fake.ChildProcesses.Requests.Single();
        Assert.AreEqual("run", how);
        Assert.AreEqual("/bin/sh", request.Program);
        Assert.AreSequenceEqual(["-c", "trash-put --trash-dir ~/t \"$@\"", "gdu", "/work/t/big.bin"], request.Arguments);
        Assert.AreEqual("/work/t/big.bin", request.Variables["GDU_TRASH_PATH"]);
        Assert.IsFalse(request.DiscardsOutput);
        Assert.DoesNotContain("big.bin", driver.All());
        Assert.Contains(" Items: 6 ", driver.Rows()[^1]);
    }

    [TestMethod]
    [DataRow("mv \"$1\" ~/t/")]
    [DataRow("mv ${1} ~/t/")]
    [DataRow("echo \"$@\"")]
    [DataRow("echo $*")]
    public void Run_TrashCommandThatPlacesThePath_GetsNoneAppended(string command)
    {
        SessionDriver driver = Showing(command);

        Confirm(driver);

        Assert.AreEqual(command, driver.Fake.ChildProcesses.Requests.Single().Request.Arguments[1]);
    }

    [TestMethod]
    public void Run_HostileName_ReachesTheCommandAsOneArgumentOutsideTheScript()
    {
        const string Name = "x'; rm -rf $(id) \"`";
        files.Entries["/work/t/" + Name] = DiskEntryKind.File;
        FakeChildProcesses programs = new();

        new CommandTrash("t", programs, files).Move("/work/t/" + Name, Name);

        ChildProcessRequest request = programs.Requests.Single().Request;
        Assert.AreEqual("t \"$@\"", request.Arguments[1]);
        Assert.AreEqual("/work/t/" + Name, request.Arguments[^1]);
    }

    [TestMethod]
    public void Run_TrashCommandThatFails_SaysWhyAndKeepsTheItemListed()
    {
        SessionDriver driver = Showing("say \"no\"");
        driver.Fake.ChildProcesses.Result = new ChildProcessResult("exit status 1", "  boom\n");

        Confirm(driver);

        Assert.Contains("running trash command", driver.All(columns: 100, rows: 16));
        Assert.Contains("big.bin", driver.Press(KeyKind.Enter).Rows()[2]);
        Assert.AreEqual(
            "running trash command \"say \\\"no\\\"\": exit status 1: boom",
            new CommandTrash("say \"no\"", driver.Fake.ChildProcesses, files).Move("/work/t/big.bin", "big.bin").Failure);
    }

    [TestMethod]
    public void Move_TrashCommandThatFailsSilentlyOrAtLength_IsWordedAsGdus()
    {
        FakeChildProcesses programs = new() { Result = new ChildProcessResult("exit status 3") };
        CommandTrash trash = new("t", programs, files);

        Assert.AreEqual("running trash command \"t\": exit status 3", trash.Move("/work/t/big.bin", "big.bin").Failure);

        programs.Result = new ChildProcessResult("exit status 1", new string('x', 1025));
        Assert.AreEqual($"running trash command \"t\": exit status 1: {new string('x', 1024)}...", trash.Move("/work/t/big.bin", "big.bin").Failure);
    }

    [TestMethod]
    public void Run_TrashCommandThatLeavesTheItem_KeepsItListedWithoutAnError()
    {
        SessionDriver driver = Showing("true");

        Confirm(driver);

        Assert.Contains("big.bin", driver.Rows()[2]);
        Assert.DoesNotContain("═", driver.All());
        Assert.Contains(" Items: 7 ", driver.Rows()[^1]);
    }

    [TestMethod]
    [DataRow("", "move to trash is not supported on")]
    [DataRow("trash-put", "trash command is not supported on")]
    public void Run_OnWindows_SaysThereIsNoTrashAndTouchesNothing(string command, string shown)
    {
        SessionDriver driver = Showing(command);

        FakeDeletionFiles windows = new() { IsWindows = true };

        Press(driver, windows).Type("l").Press(KeyKind.Enter).FinishWork();

        string screen = driver.All(columns: 100, rows: 16);
        Assert.Contains("Can't move to trash big.bin:", screen);
        Assert.Contains(shown, Words(screen));
        Assert.IsEmpty(driver.Fake.ChildProcesses.Requests);
        Assert.IsEmpty(desktop.Changes);
        Assert.IsEmpty(windows.Changes);
    }

    [TestMethod]
    public void Run_BuiltInTrash_MovesTheItemAndTakesItFromTheListing()
    {
        desktop.Entries["/work/t/big.bin"] = new(TrashEntryType.File, 420);
        SessionDriver driver = Showing(string.Empty);
        driver.Fake.Variables["HOME"] = "/home/u";

        Confirm(driver);

        Assert.IsTrue(desktop.Entries.ContainsKey("/home/u/.local/share/Trash/files/big.bin"));
        Assert.DoesNotContain("big.bin", driver.All());
    }

    [TestMethod]
    public void Run_BuiltInTrashThatFails_SaysWhyAndKeepsTheItemListed()
    {
        SessionDriver driver = Showing(string.Empty);

        Confirm(driver);

        Assert.Contains("$HOME is not defined", driver.All(columns: 100, rows: 16));
        Assert.Contains("big.bin", driver.Press(KeyKind.Enter).Rows()[2]);
    }

    [TestMethod]
    public void Run_OnMacOs_RunsTheSystemsTrash()
    {
        files.Entries["/usr/bin/trash"] = DiskEntryKind.File;
        SessionDriver driver = Showing(string.Empty);
        driver.Fake.ChildProcesses.Result = new ChildProcessResult("exit status 1");

        Confirm(driver);

        ChildProcessRequest request = driver.Fake.ChildProcesses.Requests.Single().Request;
        Assert.AreEqual("/usr/bin/trash", request.Program);
        Assert.AreSequenceEqual(["/work/t/big.bin"], request.Arguments);
        Assert.AreEqual(
            "running trash command \"/usr/bin/trash\": exit status 1",
            new MacOsTrash(driver.Fake.ChildProcesses, files).Move("/work/t/big.bin", "big.bin").Failure);
    }

    [TestMethod]
    public void Move_OnMacOsWithoutTheProgram_SaysWhatToDo()
    {
        FakeChildProcesses programs = new();

        TrashResult result = new MacOsTrash(programs, files).Move("/work/t/big.bin", "big.bin");

        Assert.AreEqual("/usr/bin/trash not found; set trash-command to a trash CLI instead", result.Failure);
        Assert.IsEmpty(programs.Requests);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Move_WhereProgramsAreRefused_StartsNone(bool isMacOs)
    {
        files.Entries["/usr/bin/trash"] = DiskEntryKind.File;
        FakeChildProcesses programs = new();
        ITrash trash = isMacOs ? new MacOsTrash(programs, files) : new CommandTrash("rm -rf", programs, files);

        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();
        TrashResult result = trash.Move("/work/t/big.bin", "big.bin");

        Assert.IsFalse(result.Moved);
        StringAssert.Contains(result.Failure, "running '");
        Assert.IsEmpty(programs.Requests);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Run_ItemBelowADirectoryThatIsALinkByNow_IsRefusedBeforeTheQuestion(bool isWindows)
    {
        FakeDeletionFiles disk = new() { IsWindows = isWindows };
        SessionDriver driver = Showing("t").Type("j").Press(KeyKind.Enter).Type("j");
        disk.Entries["/work/t/a"] = DiskEntryKind.Link;

        Press(driver, disk);

        string screen = driver.All(columns: 100, rows: 16);
        Assert.Contains("path changed on", Words(screen));
        Assert.DoesNotContain("Are you sure", screen);
        Assert.IsEmpty(driver.Fake.ChildProcesses.Requests);
    }

    [TestMethod]
    public void Run_DirectoryThatBecomesALinkAfterTheQuestion_IsNotMoved()
    {
        SessionDriver driver = Showing("t").Type("j").Press(KeyKind.Enter).Type("j");

        Press(driver);
        files.Entries["/work/t/a"] = DiskEntryKind.Link;
        driver.Type("l").Press(KeyKind.Enter).FinishWork();

        Assert.Contains("path changed on", Words(driver.All(columns: 100, rows: 16)));
        Assert.IsEmpty(driver.Fake.ChildProcesses.Requests);
    }

    [TestMethod]
    public void Run_ScannedRoot_IsRefusedWithoutAsking()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t", "/work/u");

        Press(driver);

        Assert.Contains("Can't move to trash t: a", driver.All(columns: 100, rows: 16));
    }

    [TestMethod]
    public void Run_MarkedItemsWhenTheFirstFails_AsksOnceAndKeepsBoth()
    {
        SessionDriver driver = Showing("t");
        driver.Fake.ChildProcesses.Result = new ChildProcessResult("exit status 3");

        driver.Type("  ");
        Press(driver);
        string question = driver.All(rows: 16);
        driver.Type("l").Press(KeyKind.Enter).FinishWork();

        Assert.Contains("2 items?", question);
        Assert.HasCount(1, driver.Fake.ChildProcesses.Requests);
        Assert.AreEqual(2, driver.Session.Browser.MarkedItems.Count);
    }

    [TestMethod]
    public void Run_DeletionDisabled_OnlySaysSo()
    {
        SessionDriver driver = SessionDriver.Showing(new GduTuiOptions { DeletionIsDisabled = true, TrashCommand = "t" }, "/work/t");

        Press(driver);

        Assert.AreEqual(" Deletion is disabled!", driver.Rows()[0]);
        Assert.IsEmpty(driver.Fake.ChildProcesses.Requests);
    }

    private static SessionDriver Showing(string command) => SessionDriver.Showing(new GduTuiOptions { TrashCommand = command }, "/work/t");

    // The text of a box, whose lines are wrapped to its width.
    private static string Words(string screen) =>
        string.Join(' ', screen.Split('\n').Where(row => row.Contains('║')).Select(row => row.Split('║')[1].Trim()).Where(text => text.Length > 0));

    private SessionDriver Press(SessionDriver driver, FakeDeletionFiles? disk = null)
    {
        TrashChoice choice = new(disk ?? files, () => desktop, files.Entries.ContainsKey("/usr/bin/trash"));
        new DeletionAction(DeletionMode.Trash, disk ?? files, choice.For).Run(driver.Session);
        return driver;
    }

    private void Confirm(SessionDriver driver) => Press(driver).Type("l").Press(KeyKind.Enter).FinishWork();
}
