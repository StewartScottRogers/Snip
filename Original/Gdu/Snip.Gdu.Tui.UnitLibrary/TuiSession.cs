using Snip.Gdu.Analysis;
using Snip.Gdu.Tui.Actions;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Listing;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui;

/// <summary>
/// The UI without its terminal: what the keys do and what each frame shows, as gdu's <c>keyPressed</c> and its pages.
/// It belongs to one thread; a scan running beside it is seen only through <see cref="ScanTreeLoad"/>.
/// </summary>
internal sealed class TuiSession
{
    private static readonly TimeSpan LongScan = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan MessageTime = TimeSpan.FromSeconds(2);

    private readonly GduTuiOptions options;
    private readonly TimeProvider clock;
    private readonly TuiTheme theme;
    private readonly ListingView view;
    private ScanTreeLoad? scan;
    private ProgressBox? progress;
    private ScrollBox? help;
    private ButtonDialog? dialog;
    private long scanStarted;
    private TimeSpan scanTime;
    private string? message;
    private long messageShown;

    /// <summary>Initializes a new instance of the <see cref="TuiSession"/> class, with nothing to list yet.</summary>
    /// <param name="options">The UI's options.</param>
    /// <param name="clock">The clock of scans and messages.</param>
    public TuiSession(GduTuiOptions options, TimeProvider clock)
    {
        this.options = options;
        this.clock = clock;
        theme = new TuiTheme(options.UseColours);
        ListingColumns columns = new(options.ShowApparentSize, options.ShowRelativeSize, options.ShowItemCount, options.ShowModificationTime);
        Browser = new DirectoryBrowser(new DiskItemOrder(options.DirectorySeparator), columns);
        view = new ListingView(options, theme, Browser);
    }

    /// <summary>Gets what is listed.</summary>
    public DirectoryBrowser Browser { get; }

    /// <summary>Gets how the UI ended, or <see langword="null"/> while it runs.</summary>
    public GduTuiOutcome? Outcome { get; private set; }

    /// <summary>Shows the progress of a scan until <see cref="Finish"/>.</summary>
    /// <param name="started">The scan, just started.</param>
    public void StartScan(ScanTreeLoad started)
    {
        scan = started;
        scanStarted = clock.GetTimestamp();
        progress = new ProgressBox(theme, started, options.SizeText, () => clock.GetElapsedTime(scanStarted));
    }

    /// <summary>Lists what a scan or an import gave, or shows its error.</summary>
    /// <param name="result">The result.</param>
    public void Finish(TreeLoadResult result)
    {
        if (scan is not null)
        {
            scanTime = clock.GetElapsedTime(scanStarted);
            scan = null;
            progress = null;
        }

        if (result.Root is not null)
        {
            Browser.Show(result.Root);
        }
        else
        {
            dialog = new ButtonDialog(theme, theme.ErrorBackground, result.ErrorText!, ["ok"], _ => dialog = null);
        }
    }

    /// <summary>Shows a message in the header for two seconds.</summary>
    /// <param name="text">The message.</param>
    public void ShowMessage(string text)
    {
        message = text;
        messageShown = clock.GetTimestamp();
    }

    /// <summary>Quits without asking, as Ctrl+C and the signals do.</summary>
    public void QuitNow() => Outcome = new GduTuiOutcome { ClearsProgressIndicator = true };

    /// <summary>Acts on a key.</summary>
    /// <param name="key">The key.</param>
    public void Press(KeyPress key)
    {
        if (help is not null && ClosesHelp(key))
        {
            help = null;
        }
        else if (key.Kind == KeyKind.Interrupt)
        {
            Interrupt();
        }
        else if (dialog is not null)
        {
            PressInDialog(key);
        }
        else
        {
            PressOutsideDialog(key);
        }
    }

    /// <summary>Draws a frame.</summary>
    /// <param name="columns">The terminal's width.</param>
    /// <param name="rows">The terminal's height.</param>
    public ScreenBuffer Draw(int columns, int rows)
    {
        if (message is not null && clock.GetElapsedTime(messageShown) >= MessageTime)
        {
            message = null;
        }

        ScreenBuffer screen = new(columns, rows);
        view.Draw(screen, message ?? ListingView.HeaderText);
        foreach (IPage? page in (IPage?[])[progress, help, dialog])
        {
            page?.Draw(screen);
        }

        return screen;
    }

    private static bool ClosesHelp(KeyPress key) => key.Kind == KeyKind.Escape || key.Character is 'q' or '?';

    private void PressOutsideDialog(KeyPress key)
    {
        if (key.Character is 'q' or 'Q')
        {
            Quit(printsPath: key.Character == 'Q');
        }
        else if (progress is not null)
        {
            PressDuringScan(key);
        }
        else
        {
            PressInListing(key);
        }
    }

    private void Interrupt()
    {
        if (options.InterruptQuits || dialog is not null || !StopScan())
        {
            QuitNow();
        }
    }

    // gdu's cancelScan: false when there is nothing to stop, or it is already stopping.
    private bool StopScan()
    {
        if (progress is null || progress.IsStopping)
        {
            return false;
        }

        progress.IsStopping = true;
        scan!.Stop();
        return true;
    }

    // An error's dialog lets q quit; a question's has the keys to itself.
    private void PressInDialog(KeyPress key)
    {
        if (Browser.Current is null && scan is null && key.Character is 'q' or 'Q')
        {
            Quit(printsPath: key.Character == 'Q');
        }
        else
        {
            dialog!.Press(key);
        }
    }

    private void PressDuringScan(KeyPress key)
    {
        if (key.Kind == KeyKind.Escape)
        {
            StopScan();
        }
        else if (key.Kind == KeyKind.Tab)
        {
            RunAction('\t');
        }
    }

    private void PressInListing(KeyPress key)
    {
        if (help is not null)
        {
            help.Press(key);
            return;
        }

        switch (key)
        {
            case { Character: '?' }:
                ShowHelp();
                break;
            case { Kind: KeyKind.Left } or { Character: 'h' }:
                Browser.OpenParent();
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

    // Unlike Enter, the right arrow does not go up from the /.. row.
    private void OpenSelectedDirectory()
    {
        if (Browser.SelectedRow < Browser.Rows.Count && Browser.Rows[Browser.SelectedRow].Item is not null)
        {
            Browser.OpenSelected();
        }
    }

    private void RunAction(char key)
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

    private void ShowHelp() => help = new ScrollBox(theme, " gdu help ", [.. HelpLines.All.Select(line => new StyledText()
        .Append(line.Keys, theme.HelpKey)
        .Append(line.Description + (line.IsNotYetPorted ? " (not ported)" : string.Empty), theme.BoxText))]);

    private void Quit(bool printsPath)
    {
        string? question = QuitQuestion();
        if (question is null)
        {
            End(printsPath);
            return;
        }

        dialog = new ButtonDialog(theme, theme.QuestionBackground, question, ["no", "yes", "don't ask me again"], button =>
        {
            dialog = null;
            if (button > 0)
            {
                End(printsPath);
            }
        });
    }

    private string? QuitQuestion()
    {
        TimeSpan time = scan is null ? scanTime : clock.GetElapsedTime(scanStarted);
        if (!AsksBeforeQuitting(time))
        {
            return null;
        }

        return scan is null
            ? $"Do you really want to quit gdu?\n\nThis scan took {ElapsedTimeText.Format(time)} and the results are not saved."
            : $"A scan has been running for {ElapsedTimeText.Format(time)}.\n\nDo you really want to quit gdu and abandon it?";
    }

    private bool AsksBeforeQuitting(TimeSpan scanning) =>
        options.ConfirmQuit && scanning >= LongScan && (scan is not null || Browser.Current is not null);

    private void End(bool printsPath) =>
        Outcome = new GduTuiOutcome { ClearsProgressIndicator = true, PrintedPath = printsPath ? Browser.CurrentPath : null };
}
