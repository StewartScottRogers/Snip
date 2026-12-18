using System.Text;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// Quotes one value fzf inserts into a command (a placeholder's text) for the shell that runs it,
/// translated from <c>QuoteEntry</c> and <c>escapeArg</c> in fzf 0.76.0's <c>src/util/util_unix.go</c>
/// and <c>src/util/util_windows.go</c> (MIT).
/// </summary>
public static class FzfShellQuoting
{
    /// <summary>The characters fzf's <c>escapeRegex</c> puts a <c>^</c> before for <c>cmd</c>.</summary>
    private const string CaretEscapedCharacters = "&|<>()^%!\"";

    /// <summary>Quotes <paramref name="entry"/> for a shell of <paramref name="kind"/>.</summary>
    /// <param name="kind">The shell's kind.</param>
    /// <param name="entry">The text to insert.</param>
    /// <returns>The quoted text.</returns>
    public static string Quote(FzfShellKind kind, string entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return kind switch
        {
            FzfShellKind.Fish => "'" + entry.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("'", "\\'", StringComparison.Ordinal) + "'",
            FzfShellKind.Nushell => "\"" + entry.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"",
            FzfShellKind.Cmd => QuoteForCmd(entry),
            FzfShellKind.WindowsPowerShell or FzfShellKind.Pwsh =>
                "'" + entry.Replace("\"", "\\\"", StringComparison.Ordinal).Replace("'", "''", StringComparison.Ordinal) + "'",
            _ => "'" + entry.Replace("'", "'\\''", StringComparison.Ordinal) + "'",
        };
    }

    private static string QuoteForCmd(string entry)
    {
        StringBuilder quoted = new("^\"");
        int backslashes = 0;
        foreach (char c in entry)
        {
            if (c == '"')
            {
                quoted.Append('\\', backslashes + 1);
            }

            backslashes = c == '\\' ? backslashes + 1 : 0;
            AppendWithCaret(quoted, c);
        }

        quoted.Append('\\', backslashes);
        return quoted.Append("^\"").ToString();
    }

    private static void AppendWithCaret(StringBuilder quoted, char c)
    {
        if (CaretEscapedCharacters.Contains(c, StringComparison.Ordinal))
        {
            quoted.Append('^');
        }

        quoted.Append(c);
    }
}
