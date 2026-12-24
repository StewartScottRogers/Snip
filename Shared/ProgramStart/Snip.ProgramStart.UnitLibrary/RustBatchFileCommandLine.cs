using System.Text;

namespace Snip.ProgramStart;

/// <summary>
/// How Rust's <c>std::process::Command</c> starts a batch file on Windows, as measured with fd 10.5.2 and bat 0.27.0: through <c>cmd.exe</c>,
/// with every argument written so that <c>cmd.exe</c> takes nothing in it for a command or a variable. Given to
/// <c>Process.Start</c> as it is, a batch file would run part of an argument such as <c>a&amp;b</c>, which can be the name of a file somebody else made.
/// </summary>
public static class RustBatchFileCommandLine
{
    // Every other ASCII character that is not a letter or a digit makes Rust quote the argument.
    private const string NeedNoQuotes = @"#$*+-./:?@\_";

    /// <summary>Whether Windows runs a file through <c>cmd.exe</c>. It takes no notice of dots and spaces at the end of the name.</summary>
    /// <param name="path">The file.</param>
    /// <returns><see langword="true"/> for a <c>.bat</c> or <c>.cmd</c> file.</returns>
    public static bool IsBatchFile(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        string name = path.TrimEnd('.', ' ');
        return name.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Builds the arguments of <c>cmd.exe</c> that run a batch file.</summary>
    /// <param name="batchFile">The file's full path.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <returns>The text after <c>cmd.exe</c>, or <see langword="null"/> when an argument has a line break, which cannot be passed on safely: Rust refuses it.</returns>
    public static string? ArgumentsFor(string batchFile, IEnumerable<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        StringBuilder commandLine = new($"/e:ON /v:OFF /d /c \"\"{batchFile}\"");
        foreach (string argument in arguments)
        {
            if (argument.AsSpan().ContainsAny("\r\n\0"))
            {
                return null;
            }

            commandLine.Append(' ');
            Append(commandLine, argument);
        }

        return commandLine.Append('"').ToString();
    }

    private static void Append(StringBuilder commandLine, string argument)
    {
        bool isQuoted = IsQuoted(argument);
        string quote = isQuoted ? "\"" : string.Empty;
        commandLine.Append(quote);
        int backslashes = 0;
        foreach (char character in argument)
        {
            commandLine.Append(TextBefore(character, backslashes)).Append(character);
            backslashes = character == '\\' ? backslashes + 1 : 0;
        }

        commandLine.Append('\\', isQuoted ? backslashes : 0).Append(quote);
    }

    private static bool IsQuoted(string argument) => argument.Length == 0 || argument.EndsWith('\\') || argument.Any(NeedsQuotes);

    // %cd:~,% is always empty, and keeps cmd.exe from finding a variable between this % and the next.
    private static string TextBefore(char character, int backslashes) => character switch
    {
        '"' => new string('\\', backslashes) + '"',
        '%' => "%%cd:~,",
        _ => string.Empty,
    };

    private static bool NeedsQuotes(char character) =>
        char.IsAscii(character)
            ? !char.IsAsciiLetterOrDigit(character) && !NeedNoQuotes.Contains(character, StringComparison.Ordinal)
            : char.IsControl(character);
}
