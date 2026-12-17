namespace Snip.Fd.Options;

/// <summary>
/// Parses an fd 10.5.2 command line of the ported slice into <see cref="FdOptions"/>, giving fd's
/// own error text and exit code for a command line fd refuses.
/// </summary>
public static class FdCommandLineParser
{
    /// <summary>Parses <paramref name="arguments"/> as fd built for this platform would.</summary>
    /// <param name="arguments">The arguments after the command name.</param>
    /// <param name="programName">The program name clap's usage line shows, e.g. <c>fd</c>.</param>
    /// <returns>The options, or the error text and exit code.</returns>
    public static FdParseResult Parse(IReadOnlyList<string> arguments, string programName) =>
        Parse(arguments, programName, !OperatingSystem.IsWindows());

    /// <summary>Parses <paramref name="arguments"/> as fd built for Unix or for Windows would.</summary>
    /// <param name="arguments">The arguments after the command name.</param>
    /// <param name="programName">The program name clap's usage line shows.</param>
    /// <param name="unix">Whether to parse as fd built for Unix, which knows <c>--owner</c>.</param>
    /// <returns>The options, or the error text and exit code.</returns>
    internal static FdParseResult Parse(IReadOnlyList<string> arguments, string programName, bool unix)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(programName);
        try
        {
            return FdParseResult.Success(new FdCommandLineReader(arguments, programName, unix).ReadAll());
        }
        catch (FdCommandLineException error)
        {
            return FdParseResult.Failure(error.ErrorText, error.ExitCode);
        }
    }
}
