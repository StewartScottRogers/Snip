using System.Globalization;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Inline;

/// <summary>
/// Starts and ends fzf's non-fullscreen mode (<c>--height</c>) on the primary screen, as fzf 0.76.0's light
/// renderer does (<c>Init</c> and <c>Close</c> in <c>src/tui/light.go</c>, MIT). Start asks <see cref="FzfStartupQuery"/>
/// and waits up to <see cref="QueryTimeout"/> for the answers; it then makes room for the finder's lines by printing a
/// line feed for each line after the first, so a terminal with too little room below the cursor scrolls up, erases them, turns
/// on mouse and bracketed paste modes and moves back to the first line, where the frame writer draws. End erases
/// exactly those lines and leaves the cursor on the first of them (or, with <c>--no-clear</c>, restores the cursor
/// saved at start and leaves the lines as drawn), and leaves bracketed paste mode on when the terminal said at start that
/// it was, as a shell that runs fzf from its line editor needs. Every write is one synchronized update, as fzf's <c>flush</c> is.
/// </summary>
public sealed class FzfInlineScope
{
    /// <summary>How long fzf waits for the terminal to answer its startup queries: 500 milliseconds.</summary>
    public static readonly TimeSpan QueryTimeout = TimeSpan.FromMilliseconds(500);

    private const string CursorPositionRequest = "\u001b[6n";
    private const string MakeSpace = "\n\u001b[G";
    private const string EraseBelow = "\u001b[J";
    private const string MouseOn = "\u001b[?1000h\u001b[?1002h\u001b[?1006h";
    private const string MouseOff = "\u001b[?1000l\u001b[?1002l\u001b[?1006l";
    private const string PasteOn = "\u001b[?2004h";
    private const string PasteOff = "\u001b[?2004l";
    private const string SaveCursor = "\u001b7";
    private const string RestoreCursor = "\u001b8";

    private readonly IFzfTerminal terminal;
    private readonly FzfInlineOptions options;
    private bool isEnded;

    private FzfInlineScope(IFzfTerminal terminal, FzfInlineOptions options, FzfCursorPositionEvent? startPosition, bool wasPasteModeOn)
    {
        this.terminal = terminal;
        this.options = options;
        StartPosition = startPosition;
        WasPasteModeOn = wasPasteModeOn;
        IsMouseEnabled = options.Mouse && startPosition is not null;
        StartsOnNewLine = options.ClearOnExit && startPosition is { Column: > 0 };
    }

    /// <summary>The lines the finder takes.</summary>
    public int Lines => options.Lines;

    /// <summary>Where the terminal said the cursor was before fzf drew anything; null when it did not answer in time.</summary>
    public FzfCursorPositionEvent? StartPosition { get; }

    /// <summary>Whether mouse reporting is on: wanted, and the terminal answered the cursor position request.</summary>
    public bool IsMouseEnabled { get; }

    /// <summary>Whether the terminal said that bracketed paste mode was on at start, so that it stays on at the end; false when it did not answer.</summary>
    public bool WasPasteModeOn { get; }

    /// <summary>
    /// Whether the cursor was not at the start of its line, so the finder starts on the next line and the cursor
    /// goes back to the end of the prompt on exit (only when the lines are cleared on exit).
    /// </summary>
    public bool StartsOnNewLine { get; }

    /// <summary>
    /// The terminal row of the finder's first line, from the cursor position request fzf sends once the room is made
    /// when the mouse is on (it maps mouse rows to frame rows); null when the mouse is off or no answer came in time.
    /// </summary>
    public int? AreaTopRow { get; private set; }

    /// <summary>Events read while waiting for the answers that were not answers (keys typed meanwhile), in order, for the finder to handle first.</summary>
    public IReadOnlyList<FzfTerminalEvent> PendingEvents { get; private set; } = [];

    /// <summary>
    /// Asks for the cursor position, makes room for the finder's lines and leaves the cursor at the first of them. When that is
    /// cancelled or fails after the lines were made, they are erased and the modes put back before it throws.
    /// </summary>
    /// <param name="terminal">The terminal, already in raw mode.</param>
    /// <param name="options">The resolved height, <c>--no-clear</c> and <c>--no-mouse</c>.</param>
    /// <param name="timeProvider">The clock the waits for the terminal's answers run on.</param>
    /// <param name="cancellationToken">Cancels the writes and the waits.</param>
    /// <returns>The started scope; end it with <see cref="EndAsync"/>.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="FzfInlineOptions.Lines"/> is less than 1.</exception>
    public static async ValueTask<FzfInlineScope> StartAsync(IFzfTerminal terminal, FzfInlineOptions options, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(terminal);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.Lines, 1, nameof(options));

        FzfStartupAnswers startup = await FzfStartupQuery.AskAsync(terminal, options.TerminalProgram, timeProvider, cancellationToken);
        FzfInlineScope scope = new(terminal, options, startup.CursorPosition, startup.WasPasteModeOn);
        await SynchronizedUpdate.WriteAsync(terminal, scope.StartBody(), cancellationToken);
        List<FzfTerminalEvent> pending = [.. startup.OtherEvents];
        if (scope.IsMouseEnabled)
        {
            await scope.ReadAreaTopRowAsync(timeProvider, pending, cancellationToken);
        }

        scope.PendingEvents = pending;
        return scope;
    }

    /// <summary>
    /// Erases the finder's lines and leaves the cursor on the first of them (back at the end of the prompt when
    /// <see cref="StartsOnNewLine"/>), or with <c>--no-clear</c> restores the cursor saved at start; then turns the
    /// mouse off, and bracketed paste mode off unless <see cref="WasPasteModeOn"/>.
    /// </summary>
    /// <param name="cursorFrameRow">The frame row the cursor is on now, where the frame writer last left it.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when the bytes are written.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="cursorFrameRow"/> is outside the finder's lines.</exception>
    /// <exception cref="InvalidOperationException">The scope has already ended.</exception>
    public ValueTask EndAsync(int cursorFrameRow, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cursorFrameRow);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cursorFrameRow, Lines);
        if (isEnded)
        {
            throw new InvalidOperationException("The inline scope has already ended.");
        }

        isEnded = true;
        string leave = options.ClearOnExit ? ClearBody(cursorFrameRow) : RestoreCursor;
        return SynchronizedUpdate.WriteAsync(terminal, leave + RestoredModes(), cancellationToken);
    }

    private static string Csi(int count, char final) => "\u001b[" + count.ToString(CultureInfo.InvariantCulture) + final;

    private async ValueTask ReadAreaTopRowAsync(TimeProvider timeProvider, List<FzfTerminalEvent> pending, CancellationToken cancellationToken)
    {
        Task<TerminalAnswers> answering = CursorReportWait.ReadAnswersAsync(terminal, 1, QueryTimeout, timeProvider, pending, cancellationToken).AsTask();
        await ((Task)answering).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!answering.IsCompletedSuccessfully)
        {
            // The caller gets no scope to end, and the cursor is on the first line.
            await EndAsync(0, CancellationToken.None);
        }

        AreaTopRow = (await answering).CursorPositions.ElementAtOrDefault(0)?.Row;
    }
    private string StartBody()
    {
        StringBuilder body = new();
        if (StartsOnNewLine)
        {
            body.Append(MakeSpace);
        }

        if (options.ClearOnExit)
        {
            body.Append(EraseBelow);
        }

        body.Insert(body.Length, MakeSpace, Lines - 1);
        body.Append(ModesOn());
        return body.Append(BackToFirstLine()).ToString();
    }

    private string ModesOn() => (IsMouseEnabled ? MouseOn : string.Empty) + PasteOn;

    private string BackToFirstLine()
    {
        // CSI 0 A means one row up, not none, so a single line moves nowhere.
        string up = Lines > 1 ? Csi(Lines - 1, 'A') : string.Empty;
        string save = options.ClearOnExit ? string.Empty : SaveCursor;
        string askTop = IsMouseEnabled ? CursorPositionRequest : string.Empty;
        return up + "\u001b[G\u001b[K" + save + askTop;
    }

    private string ClearBody(int cursorFrameRow)
    {
        StringBuilder body = new();
        if (cursorFrameRow > 0)
        {
            body.Append(Csi(cursorFrameRow, 'A'));
        }

        body.Append('\r').Append(EraseBelow);
        if (StartsOnNewLine)
        {
            body.Append("\u001b[A").Append(Csi(StartPosition!.Column + 1, 'G'));
        }

        return body.ToString();
    }

    private string RestoredModes() => (IsMouseEnabled ? MouseOff : string.Empty) + (WasPasteModeOn ? PasteOn : PasteOff);
}
