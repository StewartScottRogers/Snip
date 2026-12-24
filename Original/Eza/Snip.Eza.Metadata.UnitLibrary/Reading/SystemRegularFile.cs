using System.Diagnostics.CodeAnalysis;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Tells a regular file from everything else a path can lead to. Opening a named pipe waits for a writer and a device such as
/// <c>/dev/zero</c> never ends, so a caller that reads files other people can place asks this first.
/// </summary>
public static class SystemRegularFile
{
    private const int FileTypeMask = 0xF000;
    private const int RegularFileType = 0x8000;

    /// <summary>Returns whether a path leads to a regular file, through any links.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="false"/> for a directory, a pipe, a socket, a device and a path that leads nowhere.</returns>
    public static bool Exists(string path) => File.Exists(path) && IsRegular(path);

    /// <summary>Returns whether a path leads, through any links, to a file that is not a regular one: a pipe, a socket or a device.</summary>
    /// <param name="path">The path, or <see langword="null"/> for none.</param>
    /// <returns><see langword="true"/> for such a file; never on Windows, where a directory holds none.</returns>
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    public static bool IsSpecial(string? path) => !OperatingSystem.IsWindows() && path is not null && File.Exists(path) && !IsRegular(path);

    // Not measured: coverage is measured on Windows only, where every file File.Exists finds is a regular one.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static bool IsRegular(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            return true;
        }

        try
        {
            return (UnixFileStatus.ReadTarget(path).Mode & FileTypeMask) == RegularFileType;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
