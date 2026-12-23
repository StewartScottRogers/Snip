using Snip.Bat.Themes.Selection;
using Snip.TerminalDevices;

namespace Snip.Bat.ColourSchemes;

/// <summary>
/// Asks the terminal for its colours, as bat does through the terminal-colorsaurus crate 1.0.3 (MIT, Bat.md), at most once a run.
/// A terminal that never answers costs one second. What the user types meanwhile is left unread or typed again afterwards, where
/// bat loses it (ADR-0217).
/// </summary>
/// <param name="system">The environment and the terminal.</param>
/// <param name="output">What the command writes to.</param>
internal sealed class TerminalColourSchemeDetector(BatSystem system, TextWriter output) : IColourSchemeDetector
{
    /// <summary>The crate's own time limit.</summary>
    internal static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(1);

    /// <summary>How often the unread input is counted, where that is how an answer is told from a key.</summary>
    internal static readonly TimeSpan CountInterval = TimeSpan.FromMilliseconds(10);

    // The bytes of the shortest answer, ESC [ ? 6 c. A typed character has at most 4 and a cursor key 3.
    private const int ShortestAnswer = 5;

    // Two runs in one process (the .NET API, the MCP server) must not each save the other's raw mode as the one to restore.
    private static readonly Lock TerminalInUse = new();

    private ColourScheme? detected;
    private bool hasAsked;

    /// <inheritdoc/>
    public bool ShouldDetect => system.Pagers.IsTerminal(output);

    /// <inheritdoc/>
    public ColourScheme? Detect()
    {
        if (!hasAsked)
        {
            hasAsked = true;
            detected = CanAnswer() ? AskTerminal() : null;
        }

        return detected;
    }

    // The crate's quirks.rs: these terminals answer wrongly or not at all.
    private bool CanAnswer() => system.Terminal.HasStandardStream && system.ReadVariable("TERM") switch
    {
        null => system.Windows,
        "dumb" or "screen" or "Eterm" => false,
        string terminalName => !terminalName.StartsWith("screen.", StringComparison.Ordinal),
    };

    private ColourScheme? AskTerminal()
    {
        TerminalColourAnswers answers = new();
        lock (TerminalInUse)
        {
            try
            {
                using ITerminalDevice device = system.Terminal.Open();
                ReadAnswersInRawMode(device, answers);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // No terminal, or none that can be asked: bat falls back to its default theme too.
            }

            byte[] typed = answers.TypedInput();
            if (typed.Length > 0)
            {
                system.Terminal.TypeAgain(typed);
            }
        }

        return answers.ColourScheme;
    }

    private void ReadAnswersInRawMode(ITerminalDevice device, TerminalColourAnswers answers)
    {
        using IDisposable watch = system.Terminal.WatchExit(device.RestoreMode);
        try
        {
            device.EnterRawMode();
            int? typedBefore = system.Terminal.CountUnread();
            device.Write(TerminalColourAnswers.Question);
            ReadAnswers(device, answers, typedBefore);
        }
        finally
        {
            device.RestoreMode();
        }
    }

    private void ReadAnswers(ITerminalDevice device, TerminalColourAnswers answers, int? typedBefore)
    {
        long start = system.Clock.GetTimestamp();
        if (typedBefore is int unread)
        {
            WaitForAnswer(unread, start);
        }

        TimeSpan left;
        while ((left = TimeLeft(start)) > TimeSpan.Zero && !answers.IsComplete)
        {
            answers.Add(device.Read(left));
        }
    }

    // Input that cannot be put back for certain is not read before the terminal shows that it answers: an answer comes whole,
    // typing a key at a time. So whatever is typed at a terminal that never answers stays where it is for the next program.
    private void WaitForAnswer(int unread, long start)
    {
        int arrived;
        do
        {
            system.Terminal.Pause(CountInterval);
            int counted = system.Terminal.CountUnread().GetValueOrDefault();
            arrived = counted - unread;
            unread = counted;
        }
        while (arrived < ShortestAnswer && TimeLeft(start) > TimeSpan.Zero);
    }

    private TimeSpan TimeLeft(long start) => LongestWait - system.Clock.GetElapsedTime(start);
}
