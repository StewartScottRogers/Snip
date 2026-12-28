using Snip.Gdu.Analysis;
using Snip.Gdu.Tui.Actions;
using Snip.Gdu.Tui.Actions.Filtering;
using Snip.Gdu.Tui.Devices;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Listing;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui;

/// <summary>
/// The UI without its terminal: what the keys do and what each frame shows, as gdu's <c>keyPressed</c> and its pages.
/// Its public members are what an <see cref="IKeyAction"/> has to work with. It belongs to one thread; work beside it
/// (<see cref="RunBeside"/>) comes back to that thread to finish.
/// </summary>
internal sealed class TuiSession
{
    private const char SuspendKey = '\u001a';

    private static readonly TimeSpan LongScan = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan MessageTime = TimeSpan.FromSeconds(2);

    private readonly Func<Action, bool> tryGiveTerminalBackWhile;
    private readonly ListingView view;
    private readonly List<IPage> pages = [];
    private readonly List<(Task Work, Action Finish)> workBeside = [];
    private readonly List<string> printedLines = [];
    private readonly List<Func<Action, bool>> quitGuards = [];
    private readonly List<Action> workAtTheEnd = [];
    private readonly Dictionary<Type, object> states = [];
    private ProgressBox? progress;
    private DiskScanProgress? diskProgress;
    private long scanStarted;
    private TimeSpan longestScan;
    private string? message;
    private long messageShown;
    private string followedDirectory = string.Empty;
    private readonly string? startDirectory;
    private bool hasMoved;
    private readonly TuiMouse mouse;

    /// <summary>Initializes a new instance of the <see cref="TuiSession"/> class, with nothing to list yet.</summary>
    /// <param name="options">The UI's options.</param>
    /// <param name="machine">The machine.</param>
    /// <param name="tryGiveTerminalBackWhile">Runs its argument while the terminal is given back; false when the terminal is gone afterwards.</param>
    public TuiSession(GduTuiOptions options, TuiMachine machine, Func<Action, bool> tryGiveTerminalBackWhile)
    {
        Options = options;
        Machine = machine;
        startDirectory = WorkingDirectoryOf(machine);
        this.tryGiveTerminalBackWhile = tryGiveTerminalBackWhile;
        Theme = new TuiTheme(options.UseColours, options.Colours);
        ListingColumns columns = new(options.ShowApparentSize, options.ShowRelativeSize, options.ShowItemCount, options.ShowModificationTime);
        Browser = new DirectoryBrowser(new DiskItemOrder(options.DirectorySeparator), columns) { CollapsedNameSeparator = options.CollapsePaths ? options.DirectorySeparator : null };
        Browser.StartSortedBy(options.SortBy, options.SortOrder);
        NewScan = options.NewScan;
        Disks = options.Disks is null ? null : new DiskScreen(this, options.Disks);
        view = new ListingView(options, Theme, Browser, Disks);
        mouse = new TuiMouse(this);
    }

    /// <summary>Gets the size of the frame drawn last.</summary>
    public (int Columns, int Rows) ScreenSize { get; private set; }

    /// <summary>Gets the rows of the screen that hold the table.</summary>
    public (int FirstRow, int Height) TableRows => view.TableRows(ScreenSize.Rows);

    /// <summary>Gets or sets a value indicating whether the table takes its own keys, the moves and Enter: a click on a bar takes them away until a click on the table or a page.</summary>
    public bool TableHasFocus { get; set; } = true;

    /// <summary>Gets a value indicating whether a page is shown over the listing, the filters' lines, which lie beside it, not counted.</summary>
    public bool IsCoveredByAPage => pages.Any(page => page is not FilterInputLines);

    /// <summary>Gets the filters' input lines, or <see langword="null"/> before the first filter key.</summary>
    public FilterInputLines? FilterLines => pages.OfType<FilterInputLines>().FirstOrDefault();

    /// <summary>Gets the UI's options.</summary>
    public GduTuiOptions Options { get; }

    /// <summary>Gets the machine: the clock, the environment, other programs.</summary>
    public TuiMachine Machine { get; }

    /// <summary>Gets the colours.</summary>
    public TuiTheme Theme { get; }

    /// <summary>Gets what is listed.</summary>
    public DirectoryBrowser Browser { get; }

    /// <summary>Gets the disk screen of <c>--show-disks</c>, or <see langword="null"/>.</summary>
    public DiskScreen? Disks { get; }

    /// <summary>Gets or sets what makes a new scan of the absolute paths it is given: that of the options, or that of the disk chosen last.</summary>
    public Func<IReadOnlyList<string>, ScanTreeLoad> NewScan { get; set; }

    /// <summary>Gets or sets a value indicating whether what is listed was scanned by an earlier run and may no longer be what is on the disk.</summary>
    public bool ListsEarlierRun { get; set; }

    /// <summary>Gets the scan whose progress is shown, or <see langword="null"/>.</summary>
    public ScanTreeLoad? RunningScan => progress?.Scan;

    /// <summary>Gets how the UI ended, or <see langword="null"/> while it runs.</summary>
    public GduTuiOutcome? Outcome { get; private set; }

    /// <summary>The state of one kind an action keeps for this run of the UI, new when first asked for. The actions themselves are shared by every run.</summary>
    /// <typeparam name="T">The state.</typeparam>
    public T StateOf<T>()
        where T : class, new()
    {
        if (!states.TryGetValue(typeof(T), out object? state))
        {
            state = new T();
            states.Add(typeof(T), state);
        }

        return (T)state;
    }

    /// <summary>Shows a page over everything else. It gets the keys first until <see cref="ClosePage"/>.</summary>
    /// <param name="page">The page.</param>
    public void OpenPage(IPage page)
    {
        TableHasFocus = true;
        pages.Add(page);
    }

    /// <summary>Takes a page away; does nothing when it is not shown.</summary>
    /// <param name="page">The page.</param>
    public void ClosePage(IPage page) => pages.Remove(page);

    /// <summary>Asks a question with buttons, the first one chosen. It has the keys to itself until it is answered.</summary>
    /// <param name="question">The question.</param>
    /// <param name="answers">The buttons.</param>
    /// <param name="onAnswered">Given the index of the button pressed, or -1 for Escape, once the question is gone.</param>
    public void Ask(string question, IReadOnlyList<string> answers, Action<int> onAnswered)
    {
        ButtonDialog? dialog = null;
        dialog = new ButtonDialog(Theme, Theme.QuestionBackground, question, answers, answer =>
        {
            ClosePage(dialog!);
            onAnswered(answer);
        });
        OpenPage(dialog);
    }

    /// <summary>Shows an error until it is closed. As in gdu, it takes the place of an error that is still shown.</summary>
    /// <param name="text">The error.</param>
    public void ShowError(string text)
    {
        pages.RemoveAll(page => page is ErrorDialog);
        ErrorDialog? dialog = null;
        dialog = new ErrorDialog(Theme, text, () => ClosePage(dialog!));
        OpenPage(dialog);
    }

    /// <summary>Shows a message in the header for two seconds.</summary>
    /// <param name="text">The message.</param>
    public void ShowMessage(string text)
    {
        message = text;
        messageShown = Machine.Clock.GetTimestamp();
    }

    /// <summary>Runs work on another thread while the UI goes on.</summary>
    /// <typeparam name="T">What it gives.</typeparam>
    /// <param name="work">The work, which touches nothing of the UI.</param>
    /// <param name="onFinished">Given its result, on the UI's thread.</param>
    public void RunBeside<T>(Func<T> work, Action<T> onFinished)
    {
        T result = default!;
        Task task = Machine.RunBeside(() => result = work());
        workBeside.Add((task, Finish));

        void Finish()
        {
            task.GetAwaiter().GetResult();
            onFinished(result);
        }
    }

    /// <summary>Scans beside the UI, which shows the progress; the keys can stop the scan.</summary>
    /// <param name="scan">The scan (<see cref="NewScan"/> makes one).</param>
    /// <param name="onFinished">Given its result once the progress is gone: <see cref="List"/>, or what puts it into the tree.</param>
    /// <param name="ofDisk">Shows how much of a disk was found, or <see langword="null"/>.</param>
    public void Scan(ScanTreeLoad scan, Action<TreeLoadResult> onFinished, DiskScanProgress? ofDisk = null)
    {
        scanStarted = Machine.Clock.GetTimestamp();
        ProgressBox box = new(Theme, scan, Options.SizeText, ScanTime, () => RunAction('\t'), ofDisk);
        progress = box;
        diskProgress = ofDisk;
        OpenPage(box);
        RunBeside(scan.Run, result =>
        {
            TimeSpan taken = ScanTime();
            longestScan = taken > longestScan ? taken : longestScan;
            progress = null;
            diskProgress?.End();
            diskProgress = null;
            ClosePage(box);
            onFinished(result);
        });
    }

    /// <summary>Lists a whole new tree, or shows why there is none.</summary>
    /// <param name="result">What a scan or an import gave.</param>
    public void List(TreeLoadResult result)
    {
        if (result.Root is null)
        {
            ShowError(result.ErrorText!);
        }
        else
        {
            ListsEarlierRun = result.IsOfEarlierRun;
            Browser.Show(result.Root);
        }
    }

    /// <summary>Lists the scan of a disk just chosen, or shows why there is none.</summary>
    /// <param name="result">What the scan gave.</param>
    public void ListDisk(TreeLoadResult result)
    {
        if (result.Root is null)
        {
            List(result);
        }
        else
        {
            Browser.ShowDisk(result.Root);
        }
    }

    /// <summary>
    /// Gives the terminal back as it was, does something - run a child process on it - and takes it again. The UI
    /// ends when the terminal is gone by then.
    /// </summary>
    /// <param name="work">What to do meanwhile.</param>
    public void GiveTerminalBackWhile(Action work)
    {
        if (!tryGiveTerminalBackWhile(work))
        {
            QuitNow();
        }
    }

    /// <summary>Moves the process to a directory. <see cref="Finish"/> moves it back to the one the UI started in.</summary>
    /// <param name="path">The directory's absolute path.</param>
    /// <exception cref="IOException">It cannot.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not.</exception>
    public void ChangeWorkingDirectory(string path)
    {
        Machine.ChangeWorkingDirectory(path);
        hasMoved = true;
    }

    /// <summary>Adds a line printed on standard output once the UI has ended, unless Ctrl+C ends it.</summary>
    /// <param name="line">The line; its control characters are replaced.</param>
    public void PrintAfterQuitting(string line) => printedLines.Add(line);

    /// <summary>Lets something hold up quitting with q or Q: work that would be lost.</summary>
    /// <param name="guard">Given what quits; returns true when it sees to quitting itself, now or later, and false to let it go on.</param>
    public void GuardQuitting(Func<Action, bool> guard) => quitGuards.Add(guard);

    /// <summary>Has something done once the UI has ended, however it did, with the terminal still taken.</summary>
    /// <param name="work">What to do.</param>
    public void DoAtTheEnd(Action work) => workAtTheEnd.Add(work);

    /// <summary>Stops a running scan, does what <see cref="DoAtTheEnd"/> asked for and leaves the directory <see cref="ChangeWorkingDirectory"/> moved to.</summary>
    public void Finish()
    {
        try
        {
            StopScan();
            workAtTheEnd.ForEach(work => work());
        }
        finally
        {
            MoveBackToStartDirectory();
        }
    }

    /// <summary>Quits without asking, as the signals do.</summary>
    public void QuitNow() => End([]);

    /// <summary>
    /// Acts on a signal that asks the program to end, as gdu's <c>handleSignalEvent</c> does, whatever page is shown: an
    /// interrupt stops a running scan, and everything else quits without asking.
    /// </summary>
    /// <param name="isInterrupt">Whether it is <c>SIGINT</c>.</param>
    public void ReceiveSignal(bool isInterrupt)
    {
        if (!isInterrupt || Options.InterruptQuits || !StopScan())
        {
            QuitNow();
        }
    }

    /// <summary>Ends the UI because its terminal can no longer be read or written.</summary>
    public void EndWithoutTerminal() => Outcome = new GduTuiOutcome { HasLostTerminal = true };

    /// <summary>Tells a running scan to stop and keep what it found, as gdu's <c>cancelScan</c>.</summary>
    /// <returns>False when there is none, or it is stopping already.</returns>
    public bool StopScan() => progress is not null && progress.Stop();

    /// <summary>Finishes the work beside the UI that is done (<see cref="RunBeside"/>).</summary>
    public void FinishWork()
    {
        foreach ((Task Work, Action Finish) done in workBeside.FindAll(work => work.Work.IsCompleted))
        {
            workBeside.Remove(done);
            done.Finish();
        }

        diskProgress?.TellTerminal();

        FollowListedDirectory();
    }

    /// <summary>Acts on a key.</summary>
    /// <param name="key">The key.</param>
    public void Press(KeyPress key)
    {
        if (key.Kind == KeyKind.Suspend)
        {
            RunAction(SuspendKey);
            return;
        }

        if (key.Kind == KeyKind.Mouse)
        {
            mouse.Receive(key.Mouse);
            FollowListedDirectory();
            return;
        }

        bool isOfAPage = pages.ToArray().Reverse().Any(page => page.Press(key));
        if (key.Kind == KeyKind.Interrupt)
        {
            Interrupt(isOfAPage);
        }
        else if (!isOfAPage && !IsForTheTableWithoutFocus(key))
        {
            PressInListing(key);
        }

        FollowListedDirectory();
    }

    /// <summary>Draws a frame.</summary>
    /// <param name="columns">The terminal's width.</param>
    /// <param name="rows">The terminal's height.</param>
    public ScreenBuffer Draw(int columns, int rows)
    {
        if (message is not null && Machine.Clock.GetElapsedTime(messageShown) >= MessageTime)
        {
            message = null;
        }

        ScreenSize = (columns, rows);
        ScreenBuffer screen = new(columns, rows);
        view.Draw(screen, message ?? ListingView.HeaderText);
        pages.ForEach(page => page.Draw(screen));
        return screen;
    }

    private TimeSpan ScanTime() => Machine.Clock.GetElapsedTime(scanStarted);

    // gdu's handleCtrlC. Where nothing handles it, tview ends the UI, and gdu then prints nothing.
    private void Interrupt(bool isOfAPage)
    {
        bool isStopping = progress is not null && progress.IsStopping;
        if (isOfAPage)
        {
            Outcome = new GduTuiOutcome();
        }
        else if (Options.InterruptQuits || isStopping)
        {
            QuitNow();
        }
        else if (!StopScan())
        {
            Outcome = new GduTuiOutcome();
        }
    }

    private void PressInListing(KeyPress key)
    {
        if (Disks is not null && Disks.Press(key))
        {
            return;
        }

        switch (key)
        {
            case { Character: 'q' or 'Q' }:
                Quit(printsPath: key.Character == 'Q');
                break;
            case { Character: '?' }:
                ShowHelp();
                break;
            case { Kind: KeyKind.Left } or { Character: 'h' }:
                GoUp();
                break;
            case { Kind: KeyKind.Right } or { Character: 'l' }:
                OpenSelectedDirectory();
                break;
            case { Kind: KeyKind.Enter }:
                Browser.OpenSelected();
                break;
            default:
                Browser.Move(MovementKeys.Of(key));
                RunAction(key.Character);
                break;
        }
    }

    // A click on a bar leaves the table's own keys, the moves and Enter, reaching nothing; the others are the whole UI's.
    private bool IsForTheTableWithoutFocus(KeyPress key) => !TableHasFocus && (key.Kind == KeyKind.Enter || MovementKeys.Of(key) != Movement.None);

    // Above the top there is only what --browse-parent-dirs scans; the disk screen has taken the key before this.
    private void GoUp()
    {
        if (Browser.IsAtTop && Options.BrowsesAboveRoot)
        {
            ParentDirectoryLoad.Start(this);
        }
        else
        {
            Browser.OpenParent();
        }
    }

    // Unlike Enter, the right arrow does not go up from the /.. row.
    private void OpenSelectedDirectory()
    {
        if (Browser.SelectedItem is not null)
        {
            Browser.OpenSelected();
        }
    }

    /// <summary>Does what a character key of the listing does beside moving, or says that it is not ported.</summary>
    /// <param name="key">The character.</param>
    public void RunAction(char key)
    {
        if (KeyActionCatalogue.Find(key) is IKeyAction action)
        {
            action.Run(this);
        }
        else if (HelpLines.All.FirstOrDefault(line => line.ActionKey == key && line.IsNotYetPorted) is HelpLine line)
        {
            ShowMessage($" {line.Description}: not yet ported from gdu ");
        }
    }

    private void ShowHelp()
    {
        HelpBox? help = null;
        help = new HelpBox(Theme, Options, () => ClosePage(help!));
        OpenPage(help);
    }

    private void Quit(bool printsPath)
    {
        void EndNow() => End(printsPath ? [ShownPath] : []);
        if (quitGuards.Exists(guard => guard(EndNow)))
        {
            return;
        }

        string? question = QuitQuestion();
        if (question is null)
        {
            EndNow();
            return;
        }

        Ask(question, ["no", "yes", "don't ask me again"], answer =>
        {
            if (answer > 0)
            {
                EndNow();
            }
        });
    }

    // While a scan runs, gdu's Q prints the directory its preview showed last.
    private string ShownPath => RunningScan?.Preview is { } preview ? preview.ShownPath : ListedPath;

    private string ListedPath => Disks is { IsShown: true } ? Disks.LastPath : Browser.CurrentPath;

    private string? QuitQuestion()
    {
        if (!Options.ConfirmQuit)
        {
            return null;
        }

        return progress is null ? QuestionAfterScan() : QuestionDuringScan();
    }

    private string? QuestionDuringScan()
    {
        TimeSpan scanning = ScanTime();
        return scanning < LongScan ? null : QuitQuestionText.DuringScan(scanning);
    }

    // A database keeps the scan, so quitting loses nothing.
    private string? QuestionAfterScan() => longestScan < LongScan || Browser.Current is null || Options.Database is not null
        ? null
        : QuitQuestionText.AfterScan(longestScan, canExport: KeyActionCatalogue.Find('E') is not null);

    private void End(IReadOnlyList<string> lastLines) =>
        Outcome = new GduTuiOutcome { ClearsProgressIndicator = true, PrintedLines = [.. printedLines, .. lastLines] };

    // gdu's followCurrentDirWithCwd: a directory it cannot move to is only noted in its log.
    private void FollowListedDirectory()
    {
        if (!Options.ChangesWorkingDirectory || Browser.Current is null || Browser.CurrentPath == followedDirectory || DiskItemOrder.IsVirtualTop(Browser.Current))
        {
            return;
        }

        followedDirectory = Browser.CurrentPath;
        try
        {
            ChangeWorkingDirectory(followedDirectory);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // The listing does not depend on it.
        }
    }

    // null when it cannot be read, as of a directory that was deleted.
    private static string? WorkingDirectoryOf(TuiMachine machine)
    {
        try
        {
            return machine.ReadWorkingDirectory();
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // gdu's process ends with its UI; one that runs this UI through Snip.Api goes on.
    private void MoveBackToStartDirectory()
    {
        if (!hasMoved || startDirectory is null)
        {
            return;
        }

        try
        {
            Machine.ChangeWorkingDirectory(startDirectory);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // It is gone or closed by now: the process stays where it is.
        }
    }
}
