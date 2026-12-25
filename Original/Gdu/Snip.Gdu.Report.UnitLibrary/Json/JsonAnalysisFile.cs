using System.Text;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>Reads a gdu JSON export from a file (<c>-f FILE</c>), with gdu's messages for a file it cannot open or read.</summary>
public static class JsonAnalysisFile
{
    // gdu takes a byte order mark for a character that no export starts with, and so does the reader of the text.
    private static readonly UTF8Encoding Utf8KeepingByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Opens an export on disk.</summary>
    /// <param name="path">The file's path, as given.</param>
    /// <param name="windows">Whether messages and paths are Windows'.</param>
    /// <returns>What reads it, or gives gdu's message after <c>Error: </c> when it could not be opened.</returns>
    public static JsonAnalysisInput Open(string path, bool windows) =>
        Open(path, windows, static name => new FileStream(name, FileMode.Open, FileAccess.Read, FileShare.Read), Directory.Exists);

    internal static JsonAnalysisInput Open(string path, bool windows, Func<string, Stream> openFile, Func<string, bool> isDirectory)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (isDirectory(path))
        {
            return new JsonAnalysisInput(true, () => new JsonImportOutcome(null, $"reading analysis: read {path}: {(windows ? "Incorrect function." : "is a directory")}"));
        }

        try
        {
            Stream file = openFile(path);
            return new JsonAnalysisInput(true, () => Read(file, path, windows));
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException)
        {
            string reason = UnusablePath.ReasonFor(path, windows) ?? OpenFailureText(failure, windows);
            return new JsonAnalysisInput(false, () => new JsonImportOutcome(null, $"opening input file: open {path}: {reason}"));
        }
    }

    private static JsonImportOutcome Read(Stream file, string path, bool windows)
    {
        string text;
        try
        {
            using StreamReader reader = new(file, Utf8KeepingByteOrderMark, detectEncodingFromByteOrderMarks: false);
            text = reader.ReadToEnd();
        }
        catch (IOException failure)
        {
            return new JsonImportOutcome(null, $"reading analysis: read {path}: {failure.Message}");
        }

        return JsonAnalysisReader.Read(text, windows);
    }

    private static string OpenFailureText(Exception failure, bool windows) => (failure, windows) switch
    {
        (UnauthorizedAccessException, true) => "Access is denied.",
        (UnauthorizedAccessException, false) => "permission denied",
        (DirectoryNotFoundException, true) => "The system cannot find the path specified.",
        (_, true) => "The system cannot find the file specified.",
        _ => "no such file or directory",
    };
}
