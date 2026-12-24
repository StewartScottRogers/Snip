using System.Text;
using Snip.Fzf.Finder.Execution;
using Snip.Fzf.Options;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>One run of the finder on a scripted terminal of 40 columns by 10 rows, a manual clock and scripted candidates.</summary>
internal sealed class FinderRun
{
    /// <summary>How long a test waits for something that should happen at once before it fails; no test waits this long.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private readonly CancellationTokenSource interrupt = new();
    private readonly MemoryStream output = new();
    private readonly MemoryStream errorOutput = new();
    private readonly Task<int> running;

    private FinderRun(string[] arguments, ScriptedCandidates candidates, FzfFinderPart[] parts, ObservedTerminal terminal, IFzfProcessRunner? commands = null, HeldSearches? searches = null)
    {
        Candidates = candidates;
        Terminal = terminal;
        running = FzfFinder.RunAsync(
            new FzfFinderRequest(OptionsOf(arguments), Terminal, candidates, output)
            {
                TimeProvider = Clock,
                ReadEnvironmentVariable = _ => null,
                IsWindows = false,
                Parts = parts,
                TemporaryFiles = TemporaryFiles,
                ErrorOutput = errorOutput,
                ProcessRunner = commands ?? new ScriptedProcessRunner(),
                SearchScheduler = searches ?? TaskScheduler.Default,
            },
            interrupt.Token);
    }

    public ObservedTerminal Terminal { get; }

    public ManualClock Clock { get; } = new();

    public ScriptedCandidates Candidates { get; }

    public string Output => Encoding.UTF8.GetString(output.ToArray());

    /// <summary>Gets what was written to standard error.</summary>
    public string Errors => Encoding.UTF8.GetString(errorOutput.ToArray());

    /// <summary>Gets the files placeholders wrote.</summary>
    public MemoryTemporaryFiles TemporaryFiles { get; } = new();

    /// <summary>Starts a finder that runs commands.</summary>
    public static FinderRun Executing(string[] lines, string[] arguments, IFzfProcessRunner commands, ObservedTerminal? terminal = null) =>
        new(arguments, new ScriptedCandidates().Send(lines).End(), [new FzfExecutionPart()], terminal ?? ScreenOf(40, 10), commands);

    /// <summary>Starts a finder whose candidates are all there.</summary>
    public static FinderRun Of(string[] lines, params string[] arguments) => new(arguments, new ScriptedCandidates().Send(lines).End(), [], ScreenOf(40, 10));

    /// <summary>Starts a finder on candidates the test goes on to send.</summary>
    public static FinderRun Reading(ScriptedCandidates candidates, params string[] arguments) => new(arguments, candidates, [], ScreenOf(40, 10));

    /// <summary>Starts a finder on a terminal set up beforehand and candidates the test goes on to send.</summary>
    public static FinderRun Reading(ScriptedCandidates candidates, ObservedTerminal terminal, params string[] arguments) => new(arguments, candidates, [], terminal);

    /// <summary>Starts a finder with a part, or on a terminal set up beforehand.</summary>
    public static FinderRun With(FzfFinderPart[] parts, string[] lines, string[] arguments, ObservedTerminal? terminal = null) =>
        new(arguments, new ScriptedCandidates().Send(lines).End(), parts, terminal ?? ScreenOf(40, 10));

    /// <summary>Starts a finder with a part and what runs its commands.</summary>
    public static FinderRun With(FzfFinderPart[] parts, string[] lines, string[] arguments, IFzfProcessRunner commands) =>
        new(arguments, new ScriptedCandidates().Send(lines).End(), parts, ScreenOf(40, 10), commands);

    /// <summary>Starts a finder with a part on candidates the test goes on to send.</summary>
    public static FinderRun With(FzfFinderPart[] parts, ScriptedCandidates candidates, string[] arguments) => new(arguments, candidates, parts, ScreenOf(40, 10));

    /// <summary>Starts a finder with parts and what runs its commands and searches, on candidates the test may go on to send.</summary>
    public static FinderRun With(FzfFinderPart[] parts, ScriptedCandidates candidates, string[] arguments, IFzfProcessRunner commands, HeldSearches searches) =>
        new(arguments, candidates, parts, ScreenOf(40, 10), commands, searches);

    public static ObservedTerminal ScreenOf(int columns, int rows) => new(new TerminalSize(columns, rows));

    public static FzfOptions OptionsOf(params string[] arguments)
    {
        FzfOptionsParseResult result = FzfOptionsParser.Parse(arguments, _ => null, _ => throw new InvalidOperationException("No options file is read."));
        return result.Options ?? throw new ArgumentException(result.ErrorMessage);
    }

    /// <summary>Waits until the screen has each text on some row.</summary>
    public Task SeesAsync(params string[] texts) => Terminal.SeesAsync(screen => texts.All(screen.Frame.ToString().Contains));

    /// <summary>Waits until a row is the one the list's cursor is on.</summary>
    public Task SeesCurrentAsync(string text) => Terminal.SeesAsync(screen => CurrentRowsOf(screen.Frame).Contains("▌ " + text));

    public void Press(params FzfKeyEvent[] keys) => Terminal.Script.Enqueue(keys);

    public void Type(string text) => Press([.. text.EnumerateRunes().Select(Keys.Of)]);

    public void Interrupt() => interrupt.Cancel();

    /// <summary>Waits for the finder to end.</summary>
    public Task<int> EndsAsync() => running.WaitAsync(Patience);

    /// <summary>The rows of the screen, without trailing blanks.</summary>
    public string[] Rows() => Terminal.Read(screen => RowsOf(screen.Frame).ToArray());

    private static IEnumerable<string> RowsOf(ScreenFrame frame) => Enumerable.Range(0, frame.Size.Rows).Select(row => frame.RowText(row).TrimEnd());

    // Only the current row has a background behind its text; the scroll bar beside the list is left out.
    private static IEnumerable<string> CurrentRowsOf(ScreenFrame frame) =>
        Enumerable.Range(0, frame.Size.Rows).Where(row => frame[row, 1].Style.Background != default).Select(row => frame.RowText(row).TrimEnd(' ', '│'));
}
