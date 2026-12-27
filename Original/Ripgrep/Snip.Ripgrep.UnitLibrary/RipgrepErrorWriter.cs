using Snip.UnixPaths;

namespace Snip.Ripgrep;

/// <summary>
/// Writes to standard error. At a terminal U+FFFD takes the place of control characters, so that a path or an argument in a message can
/// neither command the terminal nor forge a line. rg 16.0.0 does that only for a path that starts a message (ADR-0452). A byte of a name that is not
/// UTF-8 is written as U+FFFD, as rg writes it in a message (ADR-0473).
/// </summary>
/// <param name="error">Standard error.</param>
/// <param name="isTerminal">Whether it is a terminal, whatever standard output is.</param>
internal sealed class RipgrepErrorWriter(TextWriter error, bool isTerminal)
{
    private const char Replacement = '\uFFFD';

    /// <summary>Writes a message of one line and ends it.</summary>
    /// <param name="line">The message; a line feed in it belongs to what it quotes.</param>
    public void WriteLine(string line) => WriteLines(Quotable(line));

    /// <summary>Writes a message of several lines and ends it. Its line feeds, the carriage returns before them and its tabs stay.</summary>
    /// <param name="lines">The message, with <see cref="Quotable"/> applied to each path in it.</param>
    public void WriteLines(string lines) => error.Write(PathBytes.ReplacementTextOf(isTerminal ? Replace(lines, IsLayout) : lines) + "\n");

    /// <summary>A path, or a message of one line, as it can be put in a message of several: at a terminal without any control character.</summary>
    /// <param name="line">The path or the message.</param>
    public string Quotable(string line) => isTerminal ? Replace(line, (_, _) => false) : line;

    private static string Replace(string text, Func<string, int, bool> isKept) => string.Create(text.Length, (text, isKept), static (shown, state) =>
    {
        for (int index = 0; index < shown.Length; index++)
        {
            char character = state.text[index];
            shown[index] = char.IsControl(character) && !state.isKept(state.text, index) ? Replacement : character;
        }
    });

    private static bool IsLayout(string text, int index) => text[index] is '\n' or '\t' || text.AsSpan(index).StartsWith("\r\n");
}
