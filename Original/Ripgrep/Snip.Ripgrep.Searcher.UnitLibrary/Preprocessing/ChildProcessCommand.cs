using System.Globalization;
using System.Text;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>One child process ripgrep starts: a <c>--pre</c> preprocessor or a <c>-z</c> decompressor.</summary>
/// <param name="Program">The program, resolved as ripgrep resolves it.</param>
/// <param name="Arguments">The arguments after the program.</param>
/// <param name="StandardInputPath">The file the process reads as its standard input; null to leave standard input alone.</param>
public sealed record ChildProcessCommand(string Program, IReadOnlyList<string> Arguments, string? StandardInputPath)
{
    /// <summary>The command as Rust's <c>{:?}</c> shows it in ripgrep's messages: the program and each argument quoted, separated by spaces.</summary>
    /// <returns>For example <c>"gzip" "-d" "-c" "--" "a.gz"</c>.</returns>
    public string ToRustDebugString() => string.Join(' ', Arguments.Prepend(Program).Select(RustDebugQuoted));

    /// <summary>Quotes <paramref name="text"/> as Rust's <c>{:?}</c> quotes a string.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text in double quotes, with backslashes, quotes and control characters escaped.</returns>
    internal static string RustDebugQuoted(string text)
    {
        StringBuilder quoted = new("\"");
        foreach (char character in text)
        {
            quoted.Append(RustEscape(character));
        }

        return quoted.Append('"').ToString();
    }

    private static readonly Dictionary<char, string> SimpleEscapes = new()
    {
        ['\\'] = "\\\\",
        ['"'] = "\\\"",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['\0'] = "\\0",
    };

    private static string RustEscape(char character)
    {
        if (SimpleEscapes.TryGetValue(character, out string? escaped))
        {
            return escaped;
        }

        return char.IsControl(character) ? "\\u{" + ((int)character).ToString("x", CultureInfo.InvariantCulture) + "}" : character.ToString();
    }
}
