using System.Text;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>Formats what a failed child process wrote to standard error, as ripgrep's <c>CommandError</c> does.</summary>
internal static class CommandErrorText
{
    private static readonly string Divider = new('-', 79);

    /// <summary>The trimmed standard error between two lines of 79 dashes, each on its own line, or <c>&lt;stderr is empty&gt;</c>.</summary>
    /// <param name="standardError">The bytes the process wrote to standard error.</param>
    /// <returns>The text.</returns>
    public static string Format(byte[] standardError)
    {
        string message = Encoding.UTF8.GetString(standardError).Trim();
        return message.Length == 0 ? "<stderr is empty>" : $"\n{Divider}\n{message}\n{Divider}";
    }
}
