using System.Text;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>Reads a gdu JSON export from a file (<c>-f FILE</c>), with gdu's messages for a file it cannot open or read.</summary>
public static class JsonAnalysisFile
{
    /// <summary>Reads an export from a file on disk.</summary>
    /// <param name="path">The file's path, as given.</param>
    /// <param name="windows">Whether messages and paths are Windows'.</param>
    /// <returns>The rebuilt tree, or gdu's message after <c>Error: </c>.</returns>
    public static JsonImportOutcome Read(string path, bool windows) => Read(path, windows, File.ReadAllBytes, Directory.Exists);

    internal static JsonImportOutcome Read(string path, bool windows, Func<string, byte[]> readAllBytes, Func<string, bool> isDirectory)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (isDirectory(path))
        {
            return new JsonImportOutcome(null, $"reading analysis: read {path}: {(windows ? "Incorrect function." : "is a directory")}");
        }

        byte[] bytes;
        try
        {
            bytes = readAllBytes(path);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return new JsonImportOutcome(null, $"opening input file: open {path}: {UnusablePath.ReasonFor(path, windows) ?? OpenFailureText(failure, windows)}") { IsOpened = false };
        }

        return JsonAnalysisReader.Read(Encoding.UTF8.GetString(bytes), windows);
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
