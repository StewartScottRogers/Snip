using System.Text;

namespace Snip.ProgramStart;

/// <summary>
/// The command line Go's <c>os/exec</c> gives a program on Windows (<c>syscall.EscapeArg</c>), as fzf 0.76.0 and gdu 6.0.0 were measured to
/// write it. Only a space or a tab puts a word in quotes, so <c>cmd.exe</c>, which runs a batch file, reads an argument as it does under those two.
/// </summary>
public static class GoWindowsCommandLine
{
    /// <summary>Puts a program's name and its arguments into one command line.</summary>
    /// <param name="words">The name the program sees as its own, and then its arguments.</param>
    /// <returns>The command line.</returns>
    public static string Of(IEnumerable<string> words)
    {
        ArgumentNullException.ThrowIfNull(words);
        return string.Join(' ', words.Select(Escape));
    }

    private static string Escape(string word)
    {
        if (word.Length == 0)
        {
            return "\"\"";
        }

        bool hasBlank = word.AsSpan().ContainsAny(' ', '\t');
        string quote = hasBlank ? "\"" : string.Empty;
        return word.AsSpan().ContainsAny('"', '\\') ? WithBackslashes(word, hasBlank) : quote + word + quote;
    }

    // Backslashes count only before a quote, the closing one included: there each is doubled.
    private static string WithBackslashes(string word, bool isQuoted)
    {
        StringBuilder escaped = new(isQuoted ? "\"" : string.Empty);
        int backslashes = 0;
        foreach (char character in word)
        {
            if (character == '"')
            {
                escaped.Append('\\', backslashes + 1);
            }

            escaped.Append(character);
            backslashes = character == '\\' ? backslashes + 1 : 0;
        }

        if (isQuoted)
        {
            escaped.Append('\\', backslashes).Append('"');
        }

        return escaped.ToString();
    }
}
