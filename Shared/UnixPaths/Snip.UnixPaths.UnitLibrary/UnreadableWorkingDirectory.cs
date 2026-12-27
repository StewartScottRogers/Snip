namespace Snip.UnixPaths;

/// <summary>
/// Tells whether the working directory's path is not UTF-8 on Linux and macOS. .NET then reads it with U+FFFD and opens a relative path
/// below the folder of that name, so only what opens by bytes may use one (ADR-0468).
/// </summary>
public static class UnreadableWorkingDirectory
{
    /// <summary>Asks for the working directory and tells whether .NET would take it for another.</summary>
    /// <param name="workingDirectory">Gives the path as the system has it, read by <see cref="PathBytes"/>.</param>
    /// <returns><see langword="true"/> when it holds a byte that is not UTF-8; <see langword="false"/> also when it cannot be read, as nothing is then found from it.</returns>
    public static bool IsNotUtf8(Func<string> workingDirectory)
    {
        ArgumentNullException.ThrowIfNull(workingDirectory);
        try
        {
            return PathBytes.HasByteOutsideUtf8(workingDirectory());
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
