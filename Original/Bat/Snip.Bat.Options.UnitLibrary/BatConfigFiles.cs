namespace Snip.Bat.Options;

/// <summary>The two config files bat takes options from: the one for every user, then the user's own, whose options win because they come later.</summary>
/// <param name="SystemFile">The config file for every user.</param>
/// <param name="DefaultUserDirectory">The directory of the user's config file when neither BAT_CONFIG_PATH nor BAT_CONFIG_DIR is set.</param>
/// <param name="ReadText">Reads a config file with its byte order mark, or null when it cannot be read as UTF-8, which bat takes for no file.</param>
/// <param name="ResolvePath">Follows every link in a path, as Rust's <c>fs::canonicalize</c> does, or null when it leads nowhere.</param>
public sealed record BatConfigFiles(
    string SystemFile,
    string DefaultUserDirectory,
    Func<string, string?> ReadText,
    Func<string, string?> ResolvePath)
{
    /// <summary>Reads both files, or one when both paths lead to it.</summary>
    /// <param name="readVariable">Reads an environment variable, or null when it is not set.</param>
    /// <returns>The lines of the system's file, then those of the user's.</returns>
    internal string ReadLines(Func<string, string?> readVariable)
    {
        string userFile = UserFile(readVariable);
        if (ReadText(SystemFile) is not string systemText)
        {
            return ReadWithoutByteOrderMark(userFile);
        }

        string userText = IsSystemFile(userFile) ? string.Empty : ReadWithoutByteOrderMark(userFile);
        return WithoutByteOrderMark(systemText) + "\n" + userText;
    }

    private static string WithoutByteOrderMark(string text) => text.StartsWith('\uFEFF') ? text[1..] : text;

    private string UserFile(Func<string, string?> readVariable) =>
        readVariable("BAT_CONFIG_PATH") ?? Path.Combine(readVariable("BAT_CONFIG_DIR") ?? DefaultUserDirectory, "config");

    private string ReadWithoutByteOrderMark(string path) => WithoutByteOrderMark(ReadText(path) ?? string.Empty);

    private bool IsSystemFile(string path) => (ResolvePath(path) ?? path) == (ResolvePath(SystemFile) ?? SystemFile);
}
