using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Finder.Preview;

/// <summary>A finder with its built-in parts on a terminal of 60 columns by 10 rows, over src/main.rs, src/lib.rs, README.md and src/map.rs.</summary>
internal sealed class PreviewRun
{
    public static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(100);

    public static readonly TimeSpan HalfASecond = TimeSpan.FromMilliseconds(500);

    private readonly CancellationTokenSource interrupt = new();
    private readonly SessionPart observer = new();
    private readonly Task<int> running;

    public PreviewRun(IFzfProcessRunner commands, params string[] arguments)
        : this(commands, isWindows: false, arguments)
    {
    }

    public PreviewRun(IFzfProcessRunner commands, bool isWindows, params string[] arguments)
        : this(commands, new ScriptedCandidates().Send("src/main.rs", "src/lib.rs", "README.md", "src/map.rs").End(), new TerminalSize(60, 10), isWindows, arguments)
    {
    }

    public PreviewRun(IFzfProcessRunner commands, ScriptedCandidates candidates, TerminalSize size, bool isWindows, params string[] arguments)
    {
        Terminal = new ObservedTerminal(size);
        FzfFinderRequest request = new(FinderRun.OptionsOf(arguments), Terminal, candidates, Stream.Null)
        {
            TimeProvider = Clock,
            ReadEnvironmentVariable = _ => null,
            IsWindows = isWindows,
            ProcessRunner = commands,
            TemporaryFiles = Files,
        };
        running = FzfFinder.RunAsync(request with { Parts = [.. request.Parts, observer] }, interrupt.Token);
    }

    public ObservedTerminal Terminal { get; }

    public ManualClock Clock { get; } = new();

    public MemoryTemporaryFiles Files { get; } = new();

    public FzfFinderSession Session => observer.Session;

    public AnsiScreen Screen => Terminal.Read(screen => screen);

    public Task SeesAsync(params string[] texts) => WhileRunningAsync(Terminal.SeesAsync(screen => texts.All(screen.Frame.ToString().Contains)));

    public Task SeesNoAsync(string text) => WhileRunningAsync(Terminal.SeesAsync(screen => !screen.Frame.ToString().Contains(text, StringComparison.Ordinal)));

    /// <summary>The preview's rows, between its borders and without trailing blanks.</summary>
    public string[] PreviewRows() => [.. Enumerable.Range(1, 8).Select(row => Terminal.Read(screen => screen.Frame.RowText(row))[32..58].TrimEnd())];

    public void Press(params FzfKeyEvent[] keys) => Terminal.Script.Enqueue(keys);

    public void Interrupt() => interrupt.Cancel();

    public Task<int> EndsAsync() => running.WaitAsync(FinderRun.Patience);

    /// <summary>Waits for something, or throws what ended the finder before it came.</summary>
    private async Task WhileRunningAsync(Task awaited)
    {
        if (await Task.WhenAny(awaited, running) == running)
        {
            Assert.Fail($"The finder ended with {await running} first.");
        }

        await awaited;
    }

    /// <summary>Gives a test the session and draws nothing, as the frames are compared cell by cell.</summary>
    private sealed class SessionPart : FzfFinderPart
    {
        public FzfFinderSession Session { get; private set; } = null!;

        public override void Attach(FzfFinderSession session) => Session = session;
    }
}
