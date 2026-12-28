using Snip.Gdu.Tui.Actions;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Listing;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Processes;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui;

[TestClass]
public sealed class TuiSessionTests
{
    private static readonly GduTuiOptions Defaults = new();

    [TestMethod]
    public void Draw_ScannedDirectory_ShowsGdusListing()
    {
        string[] rows = SessionDriver.Showing(Defaults, "/work/t").Rows();

        Assert.AreSequenceEqual(
            [
                " gdu ~ Use arrow keys to navigate, press ? for help",
                " --- /work/t ---",
                "   68.4 KiB █████████▏▏big.bin",
                "    5.9 KiB ▋         ▏/a",
                "@       9 B           ▏link",
                "e       0 B           ▏/empty",
                "",
                "",
                "",
                " Total disk usage: 74.2 KiB Apparent size: 74.7 KiB Items: 7 Sorting by: size desc",
            ],
            rows);
    }

    [TestMethod]
    public void Press_EnterThenLeft_OpensTheDirectoryAndComesBackToIt()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("j").Press(KeyKind.Enter);

        string[] inside = driver.Rows();
        driver.Press(KeyKind.Left);

        Assert.AreEqual(" --- /work/t/a ---", inside[1]);
        Assert.AreEqual("                       /..", inside[2]);
        Assert.AreEqual("    4.9 KiB ████████▎ ▏/b", inside[3]);
        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
        Assert.AreEqual(1, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Press_LeftTwoLevelsDown_SelectsTheDirectoryLeftBelowTheParentRow()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("jljl");
        string inside = driver.Rows()[1];

        driver.Type("h");

        Assert.AreEqual(" --- /work/t/a/b ---", inside);
        Assert.AreEqual(" --- /work/t/a ---", driver.Rows()[1]);
        Assert.AreEqual(1, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Press_RightOnTheParentRow_StaysWhileEnterGoesUp()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("jl").Type("l").Press(KeyKind.Right);
        string stayed = driver.Rows()[1];

        driver.Press(KeyKind.Enter);

        Assert.AreEqual(" --- /work/t/a ---", stayed);
        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
    }

    [TestMethod]
    public void Press_LeftAtTheTopOrEnterOnAFile_ChangesNothing()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("h").Press(KeyKind.Enter);

        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Press_KeysBeforeThereIsATree_ChangeNothing()
    {
        SessionDriver driver = new();

        driver.Type("lhjI").Press(KeyKind.Enter);

        Assert.AreEqual(" No items to display.", driver.Rows()[^1]);
    }

    [TestMethod]
    public void Press_ToggleKeys_ShowTheColumns()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("cmB");

        Assert.AreEqual("   68.4 KiB ██████████▏     1 2026-05-05 10:20:30 big.bin", driver.Rows()[2]);
        Assert.IsTrue(driver.Type("a").Session.Browser.Columns.ShowApparentSize);
    }

    [TestMethod]
    [DataRow("n", "name asc")]
    [DataRow("nn", "name desc")]
    [DataRow("C", "itemCount asc")]
    [DataRow("M", "mtime asc")]
    [DataRow("s", "size asc")]
    public void Press_SortKeys_AscendFirstThenTurnAround(string keys, string expected)
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type(keys);

        Assert.EndsWith("Sorting by: " + expected, driver.Rows()[^1]);
    }

    [TestMethod]
    public void Press_QuestionMark_ShowsTheHelpAndMarksWhatIsNotPorted()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("?");

        string help = driver.All();

        Assert.Contains("═ gdu help ═", help);
        Assert.Contains("     up/down, k/j    Move cursor up/down   ", help);
        Assert.Contains(" a     Toggle between showing disk usage and apparent size  ", help);
        Assert.Contains(" tab     Preview results found so far (not ported)", help);
    }

    [TestMethod]
    public void Press_WhileTheHelpIsOpen_ScrollsItUntilItIsClosed()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("?");
        string first = driver.All(rows: 20);

        string last = driver.Type("G").All(rows: 20);
        bool isStillOpen = driver.Type("s").All(rows: 20).Contains("gdu help", StringComparison.Ordinal);
        string closed = driver.Press(KeyKind.Escape).All(rows: 20);

        Assert.DoesNotContain("Sort by mtime", first);
        Assert.Contains("Sort by mtime", last);
        Assert.IsTrue(isStillOpen);
        Assert.DoesNotContain("gdu help", closed);
        Assert.Contains("size desc", closed);
        Assert.IsNull(driver.Type("?q").Session.Outcome);
        Assert.DoesNotContain("gdu help", driver.Type("??").All());
    }

    [TestMethod]
    public void Press_KeyNotYetPorted_SaysSoForTwoSeconds()
    {
        // Tab, a preview during a scan, is such a key.
        SessionDriver driver = new(Defaults);
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);
        driver.Press(KeyKind.Tab);

        string shown = driver.Rows()[0];
        driver.Clock.Advance(TimeSpan.FromSeconds(2));

        Assert.AreEqual(" Preview results found so far: not yet ported from gdu", shown);
        Assert.AreEqual(ListingView.HeaderText.TrimEnd(), driver.Rows()[0]);
        Assert.AreEqual(ListingView.HeaderText.TrimEnd(), driver.Type("x").Rows()[0]);
    }

    [TestMethod]
    public void Press_Q_QuitsAndPrintsThePathOnlyWhenUpperCase()
    {
        GduTuiOutcome? lower = SessionDriver.Showing(Defaults, "/work/t").Type("q").Session.Outcome;
        GduTuiOutcome? upper = SessionDriver.Showing(Defaults, "/work/t").Type("jlQ").Session.Outcome;

        Assert.IsTrue(lower?.ClearsProgressIndicator);
        Assert.IsEmpty(lower!.PrintedLines);
        Assert.IsTrue(upper?.ClearsProgressIndicator);
        Assert.AreSequenceEqual(["/work/t/a"], upper!.PrintedLines);
    }

    [TestMethod]
    public void Press_QAfterALongScan_AsksFirst()
    {
        SessionDriver driver = AfterScanOf(TimeSpan.FromSeconds(65));

        string asked = driver.Type("q").All(rows: 20);
        bool staysOnNo = driver.Press(KeyKind.Enter).Session.Outcome is null;
        driver.Type("Ql").Press(KeyKind.Enter);

        Assert.Contains("This scan took 1m5s and the results", asked);
        Assert.IsTrue(staysOnNo);
        Assert.AreSequenceEqual(["/work/t"], driver.Session.Outcome!.PrintedLines);
    }

    [TestMethod]
    public void Press_QInTheQuestion_IsNotAnAnswer()
    {
        SessionDriver driver = AfterScanOf(TimeSpan.FromSeconds(3)).Type("qq");

        Assert.IsNull(driver.Session.Outcome);
        Assert.DoesNotContain("really want", driver.Press(KeyKind.Escape).All());
    }

    [TestMethod]
    public void Press_QAfterALongScanWithoutConfirming_Quits()
    {
        SessionDriver driver = AfterScanOf(TimeSpan.FromMinutes(1), new GduTuiOptions { ConfirmQuit = false });

        Assert.IsNotNull(driver.Type("q").Session.Outcome);
    }

    [TestMethod]
    public void Press_QAfterALongScanThatADatabaseKeeps_Quits()
    {
        SessionDriver driver = AfterScanOf(TimeSpan.FromMinutes(1), new GduTuiOptions { Database = new TuiDatabase(_ => null, new FixtureTree()) });

        Assert.IsNotNull(driver.Type("q").Session.Outcome);
    }

    [TestMethod]
    public void Press_QDuringALongScan_AsksWhetherToAbandonIt()
    {
        SessionDriver driver = new();
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);
        driver.Clock.Advance(TimeSpan.FromSeconds(4));

        string asked = driver.Type("q").All(rows: 20);

        Assert.Contains("A scan has been running for 4s.", asked);
        Assert.IsNull(driver.Type("q").Session.Outcome);
        Assert.IsNotNull(driver.Press(KeyKind.Interrupt).Session.Outcome);
    }

    [TestMethod]
    public void ReceiveSignal_InterruptDuringAScan_StopsItOnce_AndTheNextOneQuits()
    {
        SessionDriver driver = new();
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);

        driver.Session.ReceiveSignal(isInterrupt: true);

        Assert.IsNull(driver.Session.Outcome);
        driver.Session.ReceiveSignal(isInterrupt: true);
        Assert.IsTrue(driver.Session.Outcome!.ClearsProgressIndicator);
    }

    [TestMethod]
    [DataRow(true, true)]
    [DataRow(false, false)]
    public void ReceiveSignal_DuringAScan_QuitsWithoutAsking(bool isInterrupt, bool interruptQuits)
    {
        SessionDriver driver = new(new GduTuiOptions { InterruptQuits = interruptQuits });
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);
        driver.Clock.Advance(TimeSpan.FromSeconds(4));

        driver.Session.ReceiveSignal(isInterrupt);

        Assert.IsNotNull(driver.Session.Outcome);
    }

    [TestMethod]
    public void Press_QDuringAShortScan_QuitsAtOnce()
    {
        SessionDriver driver = new();
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);
        driver.Clock.Advance(TimeSpan.FromSeconds(1));

        Assert.IsNotNull(driver.Type("q").Session.Outcome);
    }

    [TestMethod]
    public void Press_EscapeDuringAScan_StopsItAndKeepsWhatWasFound()
    {
        SessionDriver driver = new();
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);

        string before = driver.Press(KeyKind.Tab).Type("s").All(rows: 20);
        string stopping = driver.Press(KeyKind.Escape, KeyKind.Escape).All(rows: 20);
        driver.FinishWork();

        Assert.Contains(" Preview results found so far: not yet ported from gdu", before);
        Assert.Contains("─ Scanning... ─", before);
        Assert.Contains("─ Stopping scan... ─", stopping);
        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
        Assert.IsEmpty(driver.Session.Browser.Rows);
    }

    [TestMethod]
    public void Press_InterruptTwiceDuringAScan_StopsItThenQuits()
    {
        SessionDriver driver = new();
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);

        bool runsOn = driver.Press(KeyKind.Interrupt).Session.Outcome is null;

        Assert.IsTrue(runsOn);
        Assert.IsNotNull(driver.Press(KeyKind.Interrupt).Session.Outcome);
    }

    [TestMethod]
    public void Press_InterruptWithCtrlCQuits_QuitsAtOnce()
    {
        SessionDriver driver = new(new GduTuiOptions { InterruptQuits = true });
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);

        Assert.IsNotNull(driver.Press(KeyKind.Interrupt).Session.Outcome);
    }

    [TestMethod]
    public void Press_InterruptInTheListing_Quits() =>
        Assert.IsNotNull(SessionDriver.Showing(Defaults, "/work/t").Press(KeyKind.Interrupt).Session.Outcome);

    [TestMethod]
    public void List_WithAnError_ShowsItUntilOkAndLetsQQuit()
    {
        SessionDriver driver = new();
        driver.Session.List(new TreeLoadResult(null, "Error reading file: unexpected end of JSON input"));

        string shown = driver.All(100, 14);
        string after = driver.Type("x").Press(KeyKind.Enter).All(100, 14);
        driver.Session.List(new TreeLoadResult(null, "again"));

        Assert.Contains("║         end of JSON input         ║", shown);
        Assert.DoesNotContain("║", after);
        Assert.AreSequenceEqual([string.Empty], driver.Type("Q").Session.Outcome!.PrintedLines);
    }

    [TestMethod]
    public void Press_CtrlCInTheListing_PrintsAndClearsNothing_AsGdu()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        driver.Session.PrintAfterQuitting("/work/t/a");

        GduTuiOutcome? outcome = driver.Press(KeyKind.Interrupt).Session.Outcome;

        Assert.IsFalse(outcome?.ClearsProgressIndicator);
        Assert.IsEmpty(outcome!.PrintedLines);
    }

    [TestMethod]
    [DataRow('q', "/work/t/a")]
    [DataRow('Q', "/work/t/a|/work/t")]
    public void PrintAfterQuitting_IsPrintedBeforeTheListedPath(char key, string expected)
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        Run(driver, session => session.PrintAfterQuitting("/work/t/a"));

        GduTuiOutcome? outcome = driver.Type(key.ToString()).Session.Outcome;

        Assert.AreSequenceEqual(expected.Split('|'), outcome!.PrintedLines);
    }

    [TestMethod]
    public void OpenPage_TextField_ReadsATextUntilEnterClosesIt()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        string? read = null;
        Run(driver, session =>
        {
            FieldPage? page = null;
            page = new FieldPage(session.Theme, text =>
            {
                session.ClosePage(page!);
                read = text;
            });
            session.OpenPage(page);
        });

        ScreenBuffer open = driver.Type("qn").Session.Draw(90, 10);
        driver.Press(KeyKind.Enter);
        ScreenBuffer closed = driver.Session.Draw(90, 10);

        Assert.AreEqual("qn", SessionDriver.Rows(open)[0][..2]);
        Assert.AreEqual((0, 2), open.Cursor);
        Assert.AreEqual("qn", read);
        Assert.IsNull(closed.Cursor);
        Assert.IsNotNull(driver.Type("q").Session.Outcome);
    }

    [TestMethod]
    public void OpenPage_TwoPages_GiveTheKeysToTheUpperOneFirst()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        List<string> read = [];
        FieldPage lower = new(driver.Session.Theme, text => read.Add("lower " + text));
        FieldPage upper = new(driver.Session.Theme, text => read.Add("upper " + text));
        driver.Session.OpenPage(lower);
        driver.Session.OpenPage(upper);

        driver.Type("a").Press(KeyKind.Enter);
        driver.Session.ClosePage(upper);
        driver.Type("b").Press(KeyKind.Enter);

        Assert.AreSequenceEqual(["upper a", "lower b"], read);
    }

    [TestMethod]
    [DataRow("", KeyKind.Enter, 0)]
    [DataRow("l", KeyKind.Enter, 1)]
    [DataRow("", KeyKind.Escape, -1)]
    public void Ask_TellsTheAnswerOnceTheQuestionIsGone(string keys, object closing, int expected)
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        int? answered = null;
        string? shownThen = null;
        Run(driver, session => session.Ask("Really?", ["yes", "no"], answer =>
        {
            answered = answer;
            shownThen = driver.All();
        }));

        string asked = driver.All();
        driver.Type(keys).Press((KeyKind)closing);

        Assert.Contains("Really?", asked);
        Assert.AreEqual(expected, answered);
        Assert.DoesNotContain("Really?", shownThen!);
    }

    [TestMethod]
    public void Press_CtrlCInAQuestion_QuitsAtOnce()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        driver.Session.Ask("Really?", ["yes"], _ => { });

        Assert.IsFalse(driver.Press(KeyKind.Interrupt).Session.Outcome?.ClearsProgressIndicator);
    }

    [TestMethod]
    public void Press_CtrlZ_IsNotGivenToAPage()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        int pressed = 0;
        driver.Session.Ask("Really?", ["yes"], _ => pressed++);

        driver.Press(KeyKind.Suspend);

        Assert.AreEqual(0, pressed);
        Assert.IsNull(driver.Session.Outcome);
        Assert.Contains("Really?", driver.All());
    }

    [TestMethod]
    public void ShowError_WhileAnotherIsShown_TakesItsPlace()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t");
        driver.Session.ShowError("It broke");

        driver.Session.ShowError("It broke again");

        Assert.Contains("It broke again", driver.All());
        Assert.DoesNotContain("It broke", driver.Press(KeyKind.Enter).All());
    }

    [TestMethod]
    public void ShowError_KeysItHasNoUseFor_ActOnTheListing()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        driver.Session.ShowError("It broke");

        string sorted = driver.Type("js").All();
        string help = driver.Type("?").All();
        string back = driver.Type("q").All();

        Assert.Contains("It broke", sorted);
        Assert.Contains("Sorting by: size asc", sorted);
        Assert.Contains("gdu help", help);
        Assert.Contains("It broke", back);
        Assert.DoesNotContain("gdu help", back);
        Assert.IsNotNull(driver.Type("q").Session.Outcome);
    }

    [TestMethod]
    public void GiveTerminalBackWhile_RunsTheChildWhileTheTerminalIsGivenBack()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        bool wasLent = false;
        driver.Fake.ChildProcesses.OnRequest = () => wasLent = driver.IsTerminalLent;
        driver.Fake.ChildProcesses.Result = new ChildProcessResult("exit status 3");
        ChildProcessResult? result = null;

        Run(driver, session => session.GiveTerminalBackWhile(() => result = session.Machine.ChildProcesses.RunOnTerminal(new ChildProcessRequest("sh", "-i"))));

        Assert.IsTrue(wasLent);
        Assert.IsFalse(driver.IsTerminalLent);
        Assert.AreEqual("exit status 3", result?.Failure);
        Assert.AreEqual("sh", driver.Fake.ChildProcesses.Requests.Single().Request.Program);
        Assert.IsNull(driver.Session.Outcome);
    }

    [TestMethod]
    public void GiveTerminalBackWhile_TheTerminalIsGoneAfterwards_Quits()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        driver.LosesTerminal = true;

        driver.Session.GiveTerminalBackWhile(() => { });

        Assert.IsNotNull(driver.Session.Outcome);
    }

    [TestMethod]
    public void Scan_AgainFromAnAction_ReplacesTheTreeListed()
    {
        GduTuiOptions options = new() { NewScan = paths => FixtureTree.Load([.. paths]) };
        SessionDriver driver = SessionDriver.Showing(options, "/work/t");

        Run(driver, session => session.Scan(session.Options.NewScan(["/work/u"]), session.List));
        string scanning = driver.All();
        driver.FinishWork();

        Assert.Contains(" Scanning... ", scanning);
        Assert.AreEqual("/work/u", driver.Session.Browser.CurrentPath);
        Assert.DoesNotContain(" Scanning... ", driver.All());
    }

    [TestMethod]
    public void Scan_AShorterOneAfterALongOne_StillAsksBeforeQuitting()
    {
        SessionDriver driver = AfterScanOf(TimeSpan.FromSeconds(5));
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);
        driver.Clock.Advance(TimeSpan.FromSeconds(1));
        driver.FinishWork();

        Assert.Contains("This scan took 5s", driver.Type("q").All(rows: 20));
    }

    [TestMethod]
    public void NewScan_NotGiven_IsAnError() =>
        Assert.ThrowsExactly<InvalidOperationException>(() => Defaults.NewScan(["/work/t"]));

    [TestMethod]
    public void RunBeside_FinishesOnTheUisThreadOnceTheWorkIsDone()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        int? finished = null;
        driver.Session.RunBeside(() => 7, result => finished = result);

        driver.Session.FinishWork();
        int? before = finished;
        driver.FinishWork();

        Assert.IsNull(before);
        Assert.AreEqual(7, finished);
    }

    [TestMethod]
    public void RunBeside_WorkThatFails_FailsOnTheUisThread()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        driver.Session.RunBeside<int>(() => throw new InvalidOperationException("bug"), _ => { });

        Assert.ThrowsExactly<InvalidOperationException>(driver.FinishWork);
    }

    [TestMethod]
    public void GuardQuitting_HoldsQuittingUpUntilItLetsGo()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t");
        Action? quit = null;
        bool holds = true;
        driver.Session.GuardQuitting(quitNow =>
        {
            quit = quitNow;
            return holds;
        });

        bool runsOn = driver.Type("Q").Session.Outcome is null;
        quit!();
        GduTuiOutcome? heldUp = driver.Session.Outcome;
        holds = false;
        SessionDriver other = SessionDriver.Showing(Defaults, "/work/t");
        other.Session.GuardQuitting(_ => holds);

        Assert.IsTrue(runsOn);
        Assert.AreSequenceEqual(["/work/t"], heldUp!.PrintedLines);
        Assert.IsNotNull(other.Type("q").Session.Outcome);
    }

    [TestMethod]
    public void StateOf_IsOneObjectPerSession()
    {
        TuiSession session = new SessionDriver().Session;

        List<string> state = session.StateOf<List<string>>();

        Assert.AreSame(state, session.StateOf<List<string>>());
        Assert.AreNotSame(state, new SessionDriver().Session.StateOf<List<string>>());
    }

    [TestMethod]
    public void Press_WithChangeCwd_MovesToEachDirectoryListed()
    {
        SessionDriver driver = SessionDriver.Showing(new GduTuiOptions { ChangesWorkingDirectory = true }, "/work/t", "/work/u");
        driver.Fake.ClosedDirectory = "/work/t/a";

        driver.FinishWork().Press(KeyKind.Enter).Type("jjk").Press(KeyKind.Down, KeyKind.Enter, KeyKind.Left);

        Assert.AreSequenceEqual(["/work/t", "/work/t/a", "/work/t"], driver.Fake.WorkingDirectories);
    }

    [TestMethod]
    public void Press_WithoutChangeCwd_StaysInTheWorkingDirectory() =>
        Assert.IsEmpty(SessionDriver.Showing(Defaults, "/work/t").Type("j").Press(KeyKind.Enter).Fake.WorkingDirectories);

    private static void Run(SessionDriver driver, Action<TuiSession> run) => new TestAction(run).Run(driver.Session);

    private static SessionDriver AfterScanOf(TimeSpan time, GduTuiOptions? options = null)
    {
        SessionDriver driver = new(options);
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);
        driver.Clock.Advance(time);
        driver.FinishWork();
        return driver;
    }

    private sealed class TestAction(Action<TuiSession> run) : IKeyAction
    {
        public void Run(TuiSession session) => run(session);
    }

    // A page of one text field, as an action would write it.
    private sealed class FieldPage(TuiTheme theme, Action<string> onEntered) : IPage
    {
        private readonly TextField field = new(string.Empty);

        public void Draw(ScreenBuffer screen) => field.Draw(screen, 0, 0, 10, theme.BoxText, hasFocus: true);

        public bool Press(KeyPress key)
        {
            if (key.Kind == KeyKind.Enter)
            {
                onEntered(field.Text);
                return true;
            }

            return field.Press(key);
        }
    }
}
