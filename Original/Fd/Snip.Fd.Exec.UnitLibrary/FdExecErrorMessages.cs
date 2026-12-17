using System.Globalization;
using System.Text;

namespace Snip.Fd.Exec;

/// <summary>fd's error lines for a command that could not be run.</summary>
internal static class FdExecErrorMessages
{
    /// <summary><c>[fd error]: Command not found: "program"</c>, the program quoted as Rust's <c>Debug</c> quotes it.</summary>
    public static string CommandNotFound(string program) => $"[fd error]: Command not found: {RustDebugQuoted(program)}";

    /// <summary><c>[fd error]: Problem while executing command: message</c>.</summary>
    public static string ProblemWhileExecuting(string message) => $"[fd error]: Problem while executing command: {message}";

    /// <summary>The text in double quotes, with backslashes, quotes and control characters escaped as Rust does.</summary>
    public static string RustDebugQuoted(string text)
    {
        StringBuilder quoted = new("\"");
        foreach (char character in text)
        {
            _ = quoted.Append(Escaped(character));
        }

        return quoted.Append('"').ToString();
    }

    private static readonly Dictionary<char, string> NamedEscapes = new()
    {
        ['\\'] = "\\\\",
        ['"'] = "\\\"",
        ['\t'] = "\\t",
        ['\r'] = "\\r",
        ['\n'] = "\\n",
    };

    private static string Escaped(char character)
    {
        if (NamedEscapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        return char.IsControl(character)
            ? string.Create(CultureInfo.InvariantCulture, $"\\u{{{(int)character:x}}}")
            : character.ToString();
    }
}
