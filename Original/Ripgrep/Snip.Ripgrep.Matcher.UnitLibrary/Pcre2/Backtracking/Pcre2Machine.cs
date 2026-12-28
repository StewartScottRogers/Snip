using System.Diagnostics;
using System.Globalization;

namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>What ends an attempt to match at one place.</summary>
internal enum Pcre2Outcome
{
    /// <summary>Nothing matched there, and the next place is tried.</summary>
    NextPlace,

    /// <summary><c>(*SKIP)</c>: the next place to try is <see cref="Pcre2Machine.SkipTo"/>.</summary>
    Skip,

    /// <summary><c>(*COMMIT)</c>: no other place is tried.</summary>
    Stop,
}

/// <summary>
/// Matches a <see cref="Pcre2Program"/> against a text by backtracking, as PCRE2 does. What to go back to is kept in a list, not in calls, so
/// no pattern overflows the stack; how much is done and kept is bounded, and so is the time.
/// </summary>
internal sealed partial class Pcre2Machine
{
    private const int MostSteps = 10_000_000;
    private const int MostFrames = 3_000_000;

    /// <summary>The most registers that calls inside one another hold between them.</summary>
    private const int MostSavedRegisters = 750_000;

    private const int StepsBetweenChecks = 4096;

    private const string MatchLimit = "PCRE2: error matching: match limit exceeded";
    private const string StackLimit = "PCRE2: error matching: JIT stack limit reached";

    private readonly Pcre2Program program;
    private readonly string text;
    private readonly bool hasInvalidBytes;
    private readonly TimeSpan limit;
    private readonly CancellationToken cancellation;
    private readonly long started = Stopwatch.GetTimestamp();
    private readonly List<Pcre2Frame> frames = [];
    private readonly int[] registers;
    private int steps;
    private int stepsSinceCheck;
    private int matchStart;

    /// <summary>Creates a machine for one search.</summary>
    /// <param name="program">The pattern.</param>
    /// <param name="text">The text.</param>
    /// <param name="hasInvalidBytes">Whether a U+FFFF in the text stands for bytes that are not UTF-8, which no class holds.</param>
    /// <param name="options">The time the search may take, and what cancels it.</param>
    public Pcre2Machine(Pcre2Program program, string text, bool hasInvalidBytes, MatcherOptions options)
    {
        this.program = program;
        this.text = text;
        this.hasInvalidBytes = hasInvalidBytes;
        limit = options.BacktrackingLimit;
        cancellation = options.Cancellation;
        registers = new int[program.RegisterCount];
    }

    /// <summary>Where the text begins for this search.</summary>
    public int TextStart { get; init; }

    /// <summary>Where the search started, which <c>\G</c> holds at.</summary>
    public int SearchStart { get; init; }

    /// <summary>The place in the text.</summary>
    public int Position { get; set; }

    /// <summary>The instruction that runs next.</summary>
    public int Next { get; set; }

    /// <summary>What was entered last and is not left; null outside everything.</summary>
    public Pcre2Scope? Scope { get; private set; }

    /// <summary>Whether the end of the pattern was reached.</summary>
    public bool IsMatched { get; set; }

    /// <summary>Why the last attempt failed.</summary>
    public Pcre2Outcome Outcome { get; private set; }

    /// <summary>The place <c>(*SKIP)</c> names.</summary>
    public int SkipTo { get; private set; }

    /// <summary>Where the text ends here.</summary>
    public int End => Scope?.End ?? text.Length;

    /// <summary>Tries to match at one place.</summary>
    /// <param name="start">The place.</param>
    /// <returns>Whether it matches.</returns>
    /// <exception cref="PatternSearchException">The search took too long, or too much.</exception>
    public bool Attempt(int start)
    {
        Array.Fill(registers, -1);
        frames.Clear();
        (Position, matchStart, Next, steps) = (start, start, 0, 0);
        (Scope, IsMatched, Outcome) = (null, false, Pcre2Outcome.NextPlace);
        while (!IsMatched)
        {
            Spend(1);
            if (!program.Instructions[Next++].Run(this) && !GoBack())
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The match that was found.</summary>
    public CapturedMatch Match()
    {
        int start = Math.Min(matchStart, Position);
        MatchSpan?[] captured = [.. Enumerable.Range(1, program.GroupCount).Select(Captured)];
        return new Pcre2BacktrackingMatch(new MatchSpan(start, Position - start), captured, program.GroupNumbers);
    }

    /// <summary>Counts work done, and every so often looks at the clock and at what cancels the search.</summary>
    /// <param name="work">How much.</param>
    /// <exception cref="PatternSearchException">The search took too long, or too much.</exception>
    public void Spend(int work)
    {
        steps += work;
        stepsSinceCheck += work;
        if (steps > MostSteps)
        {
            throw new PatternSearchException(MatchLimit, null);
        }

        if (stepsSinceCheck >= StepsBetweenChecks)
        {
            CheckTime();
        }
    }

    private void CheckTime()
    {
        stepsSinceCheck = 0;
        cancellation.ThrowIfCancellationRequested();
        if (Stopwatch.GetElapsedTime(started) > limit)
        {
            throw new PatternSearchException(MatchLimit, null);
        }
    }

    /// <summary>Remembers something to go back to.</summary>
    /// <param name="frame">What.</param>
    /// <exception cref="PatternSearchException">Too much is remembered.</exception>
    public void Push(Pcre2Frame frame)
    {
        if (frames.Count >= MostFrames)
        {
            throw new PatternSearchException(StackLimit, null);
        }

        frames.Add(frame);
    }

    /// <summary>What a register holds; -1 when nothing.</summary>
    /// <param name="register">The register.</param>
    public int Register(int register) => registers[register];

    /// <summary>Sets a register, so that going back sets it back.</summary>
    /// <param name="register">The register.</param>
    /// <param name="value">What it holds from now.</param>
    public void Set(int register, int value)
    {
        Push(new Pcre2Frame(Pcre2FrameKind.Register, register, registers[register]));
        registers[register] = value;
    }

    /// <summary>Ends a group that captures, which started where its third register says.</summary>
    /// <param name="group">The group's number.</param>
    public void Capture(int group)
    {
        Set(3 * group, registers[(3 * group) + 2]);
        Set((3 * group) + 1, Position);
    }

    /// <summary>What a group captured; null when it captured nothing.</summary>
    /// <param name="group">The group's number.</param>
    public MatchSpan? Captured(int group)
    {
        int start = registers[3 * group];
        return start < 0 ? null : new MatchSpan(start, registers[(3 * group) + 1] - start);
    }

    /// <summary>What the first of some groups captured that captured anything; null when none did.</summary>
    /// <param name="groups">The groups' numbers.</param>
    public MatchSpan? FirstCaptured(IReadOnlyList<int> groups)
    {
        foreach (int group in groups)
        {
            if (Captured(group) is MatchSpan captured)
            {
                return captured;
            }
        }

        return null;
    }

    /// <summary>Whether the text from a place to here is a script run. Looking at it counts as work done.</summary>
    /// <param name="start">The place.</param>
    public bool IsScriptRunSince(int start)
    {
        Spend(Position - start);
        return Pcre2ScriptRun.Holds(text.AsSpan(start, Position - start));
    }

    /// <summary><c>\K</c>: the match is said to start here.</summary>
    /// <returns>True.</returns>
    public bool StartMatchHere()
    {
        Push(new Pcre2Frame(Pcre2FrameKind.MatchStart, 0, matchStart));
        matchStart = Position;
        return true;
    }
}
