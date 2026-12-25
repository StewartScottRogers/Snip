using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep.Logging;

/// <summary>
/// Writes the messages of <c>--debug</c> and <c>--trace</c>. Without either option there is no log, so that nothing is
/// worked out for one.
/// </summary>
internal sealed class RipgrepLog
{
    private readonly RipgrepMessages messages;
    private readonly RipgrepLogLevel level;
    private readonly bool isWindows;

    private RipgrepLog(RipgrepMessages messages, RipgrepLogLevel level, bool isWindows)
    {
        this.messages = messages;
        this.level = level;
        this.isWindows = isWindows;
    }

    /// <summary>The log of a run; null when neither option is given.</summary>
    /// <param name="messages">Writes each message whole, whichever thread it comes from.</param>
    /// <param name="level">The level asked for.</param>
    /// <param name="isWindows">Whether paths are Windows'; rg's own source files are then named with backslashes too.</param>
    public static RipgrepLog? For(RipgrepMessages messages, RipgrepLogLevel level, bool isWindows) =>
        level == RipgrepLogLevel.None ? null : new RipgrepLog(messages, level, isWindows);

    /// <summary>Writes a message of one line, unless it needs <c>--trace</c> and only <c>--debug</c> is given.</summary>
    /// <param name="source">Where rg prints it.</param>
    /// <param name="line">The message.</param>
    public void Write(LogSource source, string line) => WriteLines(source, messages.Quotable(line));

    /// <summary>Writes a message of several lines, unless it needs <c>--trace</c> and only <c>--debug</c> is given.</summary>
    /// <param name="source">Where rg prints it.</param>
    /// <param name="lines">The message, with <see cref="RipgrepMessages.Quotable"/> applied to each path in it.</param>
    public void WriteLines(LogSource source, string lines)
    {
        if (source.Level <= level)
        {
            string file = isWindows ? source.File.Replace('/', '\\') : source.File;
            messages.Log($"{source.Level.ToString().ToUpperInvariant()}|{source.Target}|{file}:{source.Line}: {lines}");
        }
    }
}
