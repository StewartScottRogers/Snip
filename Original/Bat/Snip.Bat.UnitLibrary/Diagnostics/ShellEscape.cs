using System.Text;

namespace Snip.Bat.Diagnostics;

/// <summary>Quotes an argument for a shell, translated from the shell-escape crate 0.1.5 (MIT, Bat.md).</summary>
internal static class ShellEscape
{
    private static readonly char[] QuotedOnWindows = ['"', '\t', '\n', ' '];

    /// <summary>Quotes a text where the shell would not take it as one word.</summary>
    /// <param name="text">The text.</param>
    /// <param name="unixShell">Whether to quote for a Unix shell rather than for Windows programs.</param>
    /// <returns>The text, quoted if needed.</returns>
    public static string Escape(string text, bool unixShell) => unixShell ? ForUnixShell(text) : ForWindows(text);

    private static string ForUnixShell(string text)
    {
        if (text.Length > 0 && text.All(IsPlainInUnixShell))
        {
            return text;
        }

        return $"'{text.Replace("'", @"'\''", StringComparison.Ordinal).Replace("!", @"'\!'", StringComparison.Ordinal)}'";
    }

    private static bool IsPlainInUnixShell(char character) => char.IsAsciiLetterOrDigit(character) || "-_=/,.+".Contains(character);

    // Backslashes are doubled only before a quote, the closing one included.
    private static string ForWindows(string text)
    {
        if (text.Length > 0 && text.IndexOfAny(QuotedOnWindows) < 0)
        {
            return text;
        }

        StringBuilder quoted = new("\"");
        int backslashes = 0;
        foreach (char character in text)
        {
            if (character == '"')
            {
                quoted.Append('\\', backslashes + 1);
            }

            backslashes = character == '\\' ? backslashes + 1 : 0;
            quoted.Append(character);
        }

        return quoted.Append('\\', backslashes).Append('"').ToString();
    }
}
