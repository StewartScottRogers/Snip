using System.Globalization;
using Snip.Gdu.Scanner.Filters;
using Snip.SideEffects;

namespace Snip.Gdu;

/// <summary>
/// gdu's <c>--output-file</c> on disk: checked before the scan (an existing file opened for writing,
/// else a probe file created beside it and removed), then written whole once the export is ready.
/// </summary>
/// <param name="windows">Whether error texts are worded as on Windows.</param>
internal sealed class GduOutputFile(bool windows)
{
    /// <summary>Returns gdu's message when the file at <paramref name="path"/> cannot be written, else null; changes nothing.</summary>
    /// <param name="path">The path as given.</param>
    public string? CheckWritable(string path)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        string probe = File.Exists(path) ? path : ProbePath(path);
        try
        {
            using FileStream stream = new(probe, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite, 1, probe == path ? FileOptions.None : FileOptions.DeleteOnClose);
            return null;
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            return "opening output file: " + IgnoreFileLines.OpenFailure(probe, failure, windows);
        }
    }

    /// <summary>Writes <paramref name="text"/> as the file's whole content.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="text">The export.</param>
    public static void Write(string path, string text)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        File.WriteAllText(path, text);
    }

    /// <summary>Whether <paramref name="failure"/> is the file system refusing, which gdu reports, rather than a bug.</summary>
    /// <param name="failure">What was thrown.</param>
    public static bool IsFileFailure(Exception failure) => failure is IOException or UnauthorizedAccessException;

    // Go's os.CreateTemp(dir, ".<name>.*.tmp"): a random decimal number in place of the star.
    private static string ProbePath(string path)
    {
        string name = $".{Path.GetFileName(path)}.{((uint)Random.Shared.Next()).ToString(CultureInfo.InvariantCulture)}.tmp";
        return Path.Join(Path.GetDirectoryName(path), name);
    }
}
