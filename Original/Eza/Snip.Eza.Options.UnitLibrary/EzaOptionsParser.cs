namespace Snip.Eza.Options;

/// <summary>Parses eza 0.23.5's command line into <see cref="EzaOptions"/>, refusing a bad one with eza's exit code and clap's message, or one of Snip's own (ADR-0275).</summary>
public static class EzaOptionsParser
{
    /// <summary>Parses the command line.</summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="programName">The program name eza's usage lines start with, such as <c>eza</c> or <c>eza.exe</c>.</param>
    /// <param name="lookup">Returns an environment variable's value, or <see langword="null"/> when it is unset.</param>
    /// <param name="windowsRules">True to parse as eza's Windows build does, false as its Linux and macOS build does: only the latter takes <c>--sort=inode</c>.</param>
    /// <returns>The options, or the error text and eza's exit code.</returns>
    public static EzaOptionsParseResult Parse(IReadOnlyList<string> arguments, string programName, Func<string, string?> lookup, bool windowsRules)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(programName);
        EzaEnvironment environment = EzaEnvironment.Read(lookup);
        try
        {
            EzaParsedArguments parsed = new EzaArgumentReader(programName, windowsRules).Read(arguments);
            EzaOptions options = new(parsed, environment);
            if (environment.Strict && !options.Help && !options.Version)
            {
                EzaStrictMode.Check(parsed);
            }

            return new EzaOptionsParseResult(options, null, 0);
        }
        catch (EzaCommandLineException exception)
        {
            return new EzaOptionsParseResult(null, exception.ErrorText, exception.ExitCode);
        }
    }
}
