using System.Diagnostics.CodeAnalysis;
using Snip.Fzf.Options;

namespace Snip.Fzf;

/// <summary>Reads the file <c>FZF_DEFAULT_OPTS_FILE</c> names from the real disk, with fzf's error text when it cannot.</summary>
internal static class FzfDiskDefaultOptionsFile
{
    /// <summary>
    /// Reads the file. A missing file or folder gets the operating system's own text as fzf (Go) prints it; any other
    /// failure gets .NET's message.
    /// </summary>
    /// <param name="path">The file's path, as the variable gives it.</param>
    /// <returns>The file's text, or the error fzf reports after <c>open PATH: </c>.</returns>
    [ExcludeFromCodeCoverage(Justification = "The real disk edge: the error text differs by platform, so no single platform's tests reach every branch.")]
    public static FzfDefaultOptionsFile Read(string path)
    {
        try
        {
            return new FzfDefaultOptionsFile(File.ReadAllText(path), null);
        }
        catch (FileNotFoundException)
        {
            return new FzfDefaultOptionsFile(null, OperatingSystem.IsWindows() ? "The system cannot find the file specified." : "no such file or directory");
        }
        catch (DirectoryNotFoundException)
        {
            return new FzfDefaultOptionsFile(null, OperatingSystem.IsWindows() ? "The system cannot find the path specified." : "no such file or directory");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new FzfDefaultOptionsFile(null, error.Message);
        }
    }
}
