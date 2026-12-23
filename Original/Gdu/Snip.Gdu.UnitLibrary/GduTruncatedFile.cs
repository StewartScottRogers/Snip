using System.Diagnostics.CodeAnalysis;
using Snip.Gdu.Scanner.Filters;
using Snip.SideEffects;

namespace Snip.Gdu;

/// <summary>
/// A file opened as gdu opens its log and its config file: made when it is not there, readable by its owner alone, and
/// emptied when it is.
/// </summary>
internal static class GduTruncatedFile
{
    private const int Win32Facility = unchecked((int)0x80070000);

    /// <summary>Opens the file to write it from the start.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="windows">Whether error texts are worded as on Windows.</param>
    /// <param name="error">Go's error text (<c>open x: is a directory</c>), or null.</param>
    /// <returns>The empty file, or null with <paramref name="error"/>.</returns>
    /// <exception cref="SideEffectRefusedException">File writes are refused here.</exception>
    public static FileStream? Open(string path, bool windows, out string? error)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        if (Directory.Exists(path))
        {
            error = $"open {path}: is a directory";
            return null;
        }

        // OpenOrCreate, as Create refuses a hidden file on Windows; no buffer, so each write reaches the file at once.
        FileStreamOptions options = new() { Mode = FileMode.OpenOrCreate, Access = FileAccess.Write, Share = FileShare.ReadWrite, BufferSize = 0 };
        KeepToTheOwner(options);
        try
        {
            FileStream file = new(path, options);
            Empty(file);
            error = null;
            return file;
        }
        catch (Exception failure) when (GduOutputFile.IsFileFailure(failure) || failure is ArgumentException)
        {
            error = OpenFailure(path, failure, windows);
            return null;
        }
    }

    /// <summary>Go's text for a file that could not be opened to write it.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="failure">The failure .NET raised.</param>
    /// <param name="windows">Whether to word it as on Windows (measured) or on Linux and macOS.</param>
    internal static string OpenFailure(string path, Exception failure, bool windows) => failure switch
    {
        ArgumentException => IgnoreFileLines.OpenFailure(path, new FileNotFoundException(), windows),
        { HResult: Win32Facility | 32 } => $"open {path}: The process cannot access the file because it is being used by another process.",
        { HResult: Win32Facility | 123 } => $"open {path}: The filename, directory name, or volume label syntax is incorrect.",
        { HResult: Win32Facility | 267 } => $"open {path}: The directory name is invalid.",
        _ => IgnoreFileLines.OpenFailure(path, failure, windows),
    };

    [ExcludeFromCodeCoverage(Justification = "Does nothing on Windows, where coverage is measured; GduTruncatedFileTests check the mode elsewhere.")]
    private static void KeepToTheOwner(FileStreamOptions options)
    {
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }
    }

    // A device has no length to cut: nul cannot seek, and /dev/null says it can, at length 0, but refuses to be cut.
    private static void Empty(FileStream file)
    {
        if (file.CanSeek && file.Length > 0)
        {
            file.SetLength(0);
        }
    }
}
