using System.Globalization;
using System.Text;
using Snip.Fzf.Terminal.Inline;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Output;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// The finder's hold on the terminal: raw mode, and the alternate screen or, under <c>--height</c>, lines of the main
/// screen. It can be paused for a command that needs the terminal, as fzf 0.76.0's light renderer is (<c>src/tui/light.go</c>, MIT).
/// </summary>
/// <param name="terminal">The terminal.</param>
/// <param name="settings">What the options ask of the screen.</param>
/// <param name="timeProvider">The clock the terminal's answers are waited for on.</param>
internal sealed class FzfFinderScreen(IFzfTerminal terminal, FzfFinderScreenSettings settings, TimeProvider timeProvider)
{
    private const string MouseOn = "\u001b[?1000h\u001b[?1002h\u001b[?1006h";
    private const string MouseOff = "\u001b[?1000l\u001b[?1002l\u001b[?1006l";
    private const string PasteOn = "\u001b[?2004h";
    private const string PasteOff = "\u001b[?2004l";
    private const string ShowCursor = "\u001b[?25h";
    private const string MoveCursorHome = "\u001b[H";
    private const string ResetStyle = "\u001b[0m";
    private const string ClearFromFirstLine = "\r\u001b[J";

    private readonly FzfFrameWriter writer = new(terminal.ColourDepth);
    private IDisposable? rawMode;
    private FzfInlineScope? inline;
    private ScreenFrame? shown;
    private FrameCursor? shownCursor;
    private bool isStale;
    private bool isScreenLent;
    private bool hasMouse;
    private bool wasPasteModeOn;
    private bool areModesOn;
    private int? topRow;
    private TerminalSize topRowSize;
    private bool isTopRowStale;

    /// <summary>Gets a value indicating whether the finder holds the terminal.</summary>
    public bool IsStarted => rawMode is not null;

    /// <summary>Gets a value indicating whether a <c>--height</c> finder draws on the alternate screen for now (<c>toggle-zoom</c>).</summary>
    public bool IsZoomed { get; private set; }

    /// <summary>Gets the terminal's row the finder's first row was on when the terminal last told, or <see langword="null"/> when it never did.</summary>
    public int? TopRow => settings.IsFullscreen || IsZoomed ? 0 : topRow;

    private string ModesOn => (hasMouse ? MouseOn : string.Empty) + PasteOn;

    // A shell that runs the finder from its line editor needs paste mode left on.
    private string ModesOff => (hasMouse ? MouseOff : string.Empty) + (wasPasteModeOn ? PasteOn : PasteOff) + ShowCursor;

    /// <summary>Takes the terminal, asks it what fzf does at startup and clears the finder's lines.</summary>
    /// <param name="lines">How many lines the finder takes; the whole screen when it is full screen.</param>
    /// <param name="cancellationToken">Cancels the wait for the terminal's answers.</param>
    /// <returns>What was typed while waiting for the terminal.</returns>
    public async ValueTask<IReadOnlyList<FzfTerminalEvent>> StartAsync(int lines, CancellationToken cancellationToken)
    {
        rawMode = terminal.EnterRawMode();
        shown = null;
        if (settings.IsFullscreen)
        {
            hasMouse = settings.HasMouse;
            await terminal.WriteAsync(writer.EnterAlternateScreen(), cancellationToken);
            FzfStartupAnswers startup = await FzfStartupQuery.AskAsync(terminal, settings.TerminalProgram, timeProvider, cancellationToken);
            wasPasteModeOn = startup.WasPasteModeOn;
            areModesOn = true;
            await WriteAsync(ModesOn, cancellationToken);
            return startup.OtherEvents;
        }

        writer.Invalidate();
        inline = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(lines, settings.ClearsOnExit, settings.HasMouse, settings.TerminalProgram), timeProvider, cancellationToken);
        hasMouse = inline.IsMouseEnabled;
        wasPasteModeOn = inline.WasPasteModeOn;
        topRow = inline.AreaTopRow;
        topRowSize = terminal.Size;
        isTopRowStale = topRow is null;
        return inline.PendingEvents;
    }

    /// <summary>Draws what differs from the frame shown, and nothing when nothing does.</summary>
    /// <param name="frame">The new frame.</param>
    /// <param name="cursor">Where the cursor is shown, or <see langword="null"/> to hide it.</param>
    /// <param name="cancellationToken">Cancels the writing.</param>
    /// <returns>A task that ends when the frame is written.</returns>
    public ValueTask DrawAsync(ScreenFrame frame, FrameCursor? cursor, CancellationToken cancellationToken)
    {
        if (!isStale && frame.Equals(shown) && Nullable.Equals(cursor, shownCursor))
        {
            return ValueTask.CompletedTask;
        }

        shown = frame;
        shownCursor = cursor;
        isStale = false;
        return writer.WriteFrameAsync(terminal, frame, cursor, cancellationToken);
    }

    /// <summary>Makes the next frame be drawn whole, whatever the terminal shows, and the finder's lines be looked for before the next mouse event.</summary>
    public void Invalidate()
    {
        DrawWholeNext();
        isTopRowStale = true;
    }

    /// <summary>
    /// Makes <see cref="TopRow"/> right for a mouse event: asks the terminal again when it was resized or the finder's lines may have
    /// moved, as fzf 0.76.0's <c>checkOffset</c> does (measured). A terminal that does not answer gets the mouse turned off.
    /// </summary>
    /// <param name="reader">What reads the terminal's answer.</param>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns><see langword="false"/> when the mouse event must be ignored: the mouse is off, or the finder starts above the screen until it is drawn again.</returns>
    public async ValueTask<bool> FindTopRowAsync(FzfTerminalReader reader, CancellationToken cancellationToken)
    {
        TerminalSize size = terminal.Size;
        if (!hasMouse || IsTopRowKnownAt(size))
        {
            return hasMouse;
        }

        FrameCursor cursor = writer.Cursor;
        await WriteAsync(string.Create(CultureInfo.InvariantCulture, $"\u001b[G\u001b[6n\u001b[{cursor.Column + 1}G"), cancellationToken);
        if (await reader.ReadFirstColumnReportAsync(FzfInlineScope.QueryTimeout, timeProvider, cancellationToken) is not FzfCursorPositionEvent report)
        {
            hasMouse = false;
            await WriteAsync(MouseOff, cancellationToken);
            return false;
        }

        if (report.Row < cursor.Row)
        {
            return false;
        }

        // Kept with the size it was asked at, so a resize meanwhile makes the next mouse event ask again.
        topRow = report.Row - cursor.Row;
        topRowSize = size;
        isTopRowStale = false;
        return true;
    }

    /// <summary>Moves a <c>--height</c> finder to the alternate screen or back to its lines, which stay as they are meanwhile; the next frame is drawn whole.</summary>
    /// <param name="isZoomed">Whether it goes to the alternate screen.</param>
    /// <param name="cancellationToken">Cancels the writing.</param>
    /// <returns>A task that ends when the terminal shows the other screen.</returns>
    public async ValueTask ZoomAsync(bool isZoomed, CancellationToken cancellationToken)
    {
        if (isZoomed)
        {
            // The terminal keeps the cursor for the way back, so it must be on the first line.
            await PutCursorOnFirstLineAsync(cancellationToken);
        }

        IsZoomed = isZoomed;
        await terminal.WriteAsync(isZoomed ? writer.EnterAlternateScreen() : writer.LeaveAlternateScreen(), cancellationToken);
        shown = null;
        Invalidate();
    }

    /// <summary>Clears what the finder drew, and leaves the cursor where its first row was; the next frame is drawn whole.</summary>
    /// <param name="cancellationToken">Cancels the writing.</param>
    /// <returns>A task that ends when the screen is clear.</returns>
    public async ValueTask ClearAsync(CancellationToken cancellationToken)
    {
        await PutCursorOnFirstLineAsync(cancellationToken);
        await WriteAsync(ClearFromFirstLine, cancellationToken);
        shown = null;
        Invalidate();
    }

    /// <summary>
    /// Gives the terminal to a command for now. As in fzf (measured) a full screen finder's command gets the main screen, and a
    /// <c>--height</c> finder's an empty alternate screen, so that it does not touch the finder's lines.
    /// </summary>
    /// <param name="leavesScreen">Whether the command gets a screen of its own; otherwise what the finder drew stays.</param>
    /// <returns>A task that ends when the terminal is out of raw mode and the command can have it.</returns>
    public async ValueTask PauseAsync(bool leavesScreen)
    {
        isScreenLent = leavesScreen;
        if (leavesScreen && !settings.IsFullscreen && !IsZoomed)
        {
            // The terminal keeps the cursor for the way back, so it must be on the first line.
            await PutCursorOnFirstLineAsync(CancellationToken.None);
        }

        await WriteAsync(ModesOff, CancellationToken.None);
        rawMode!.Dispose();
        rawMode = null;
        if (leavesScreen)
        {
            await ShowCommandScreenAsync();
        }
    }

    /// <summary>Takes the terminal back after <see cref="PauseAsync"/>; the next frame is drawn whole.</summary>
    /// <returns>A task that ends when the finder has the terminal.</returns>
    public async ValueTask ResumeAsync()
    {
        rawMode = terminal.EnterRawMode();
        if (isScreenLent && !settings.IsFullscreen)
        {
            await terminal.WriteAsync(writer.LeaveAlternateScreen(), CancellationToken.None);
        }

        if (isScreenLent && (settings.IsFullscreen || IsZoomed))
        {
            await terminal.WriteAsync(writer.EnterAlternateScreen(), CancellationToken.None);
        }

        await WriteAsync(ModesOn + ResetStyle, CancellationToken.None);
        shown = null;
        DrawWholeNext();

        // A command that kept the finder's screen did not move its lines.
        isTopRowStale |= isScreenLent;
    }

    /// <summary>Gives the terminal back as it was, without the finder's lines unless <c>--no-clear</c> keeps them. Does nothing when it is not held.</summary>
    /// <returns>A task that ends when the terminal is restored.</returns>
    public async ValueTask EndAsync()
    {
        if (rawMode is null)
        {
            return;
        }

        try
        {
            await (settings.IsFullscreen ? LeaveFullscreenAsync() : LeaveLinesAsync());
        }
        finally
        {
            rawMode.Dispose();
            rawMode = null;
            inline = null;
        }
    }

    private bool IsTopRowKnownAt(TerminalSize size) => settings.IsFullscreen || IsZoomed || (!isTopRowStale && size == topRowSize);

    private void DrawWholeNext()
    {
        writer.Invalidate();
        isStale = true;
    }

    private async ValueTask ShowCommandScreenAsync()
    {
        if (writer.IsAlternateScreenActive)
        {
            await terminal.WriteAsync(writer.LeaveAlternateScreen(), CancellationToken.None);
        }

        if (!settings.IsFullscreen)
        {
            await terminal.WriteAsync(writer.EnterAlternateScreen(), CancellationToken.None);
            await WriteAsync(MoveCursorHome, CancellationToken.None);
        }
    }

    private async ValueTask LeaveFullscreenAsync()
    {
        if (settings.ClearsOnExit)
        {
            await terminal.WriteAsync(writer.LeaveAlternateScreen(), CancellationToken.None);
        }

        // Interrupted before the terminal answered, the finder has turned nothing on and does not know what to put back.
        if (areModesOn)
        {
            await WriteAsync(ModesOff, CancellationToken.None);
        }
    }

    // The inline scope clears from a row it is told; a frame drawn with its cursor at the top makes that row certain even
    // when the finder hid the cursor or a resize gave it more lines than it started with.
    private async ValueTask LeaveLinesAsync()
    {
        if (writer.IsAlternateScreenActive)
        {
            await terminal.WriteAsync(writer.LeaveAlternateScreen(), CancellationToken.None);
        }
        else
        {
            await PutCursorOnFirstLineAsync(CancellationToken.None);
        }

        if (inline is not null)
        {
            await inline.EndAsync(0, CancellationToken.None);
        }
    }

    private ValueTask PutCursorOnFirstLineAsync(CancellationToken cancellationToken) =>
        shown is null ? ValueTask.CompletedTask : writer.WriteFrameAsync(terminal, shown, new FrameCursor(0, 0), cancellationToken);

    private ValueTask WriteAsync(string text, CancellationToken cancellationToken) => terminal.WriteAsync(Encoding.UTF8.GetBytes(text), cancellationToken);
}
