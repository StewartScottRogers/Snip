namespace Snip.Miller.Options;

/// <summary>A parsed Miller command line: the options, the verb chain, and what to do with them.</summary>
/// <param name="Outcome">What the command line asks for.</param>
/// <param name="Options">The options, from <c>.mlrrc</c> and the main flags.</param>
/// <param name="Verbs">The verb chain, split on <c>then</c>.</param>
/// <param name="TerminalArguments">For <see cref="MillerCommandLineOutcome.Terminal"/>, the terminal's name and its arguments.</param>
/// <param name="Request">For <see cref="MillerCommandLineOutcome.Information"/>, the flag that asked, such as <c>--version</c>.</param>
/// <param name="ErrorMessage">For <see cref="MillerCommandLineOutcome.Error"/>, the whole message, without a final newline.</param>
/// <param name="ExitCode">The exit code when the outcome ends the run without running the chain.</param>
public sealed record MillerCommandLine(
    MillerCommandLineOutcome Outcome,
    MillerOptions Options,
    IReadOnlyList<MillerVerbSegment> Verbs,
    IReadOnlyList<string> TerminalArguments,
    string Request,
    string ErrorMessage,
    int ExitCode)
{
    /// <summary>Makes a command line that runs <paramref name="verbs"/>.</summary>
    /// <param name="options">The options.</param>
    /// <param name="verbs">The verb chain.</param>
    /// <returns>The command line.</returns>
    public static MillerCommandLine ForRun(MillerOptions options, IReadOnlyList<MillerVerbSegment> verbs)
        => new(MillerCommandLineOutcome.Run, options, verbs, [], "", "", 0);

    /// <summary>Makes a command line that runs a terminal.</summary>
    /// <param name="options">The options.</param>
    /// <param name="terminalArguments">The terminal's name and its arguments.</param>
    /// <returns>The command line.</returns>
    public static MillerCommandLine ForTerminal(MillerOptions options, IReadOnlyList<string> terminalArguments)
        => new(MillerCommandLineOutcome.Terminal, options, [], terminalArguments, "", "", 0);

    /// <summary>Makes a command line that asks for information and exits 0.</summary>
    /// <param name="request">The flag that asked.</param>
    /// <returns>The command line.</returns>
    public static MillerCommandLine ForInformation(string request)
        => new(MillerCommandLineOutcome.Information, new MillerOptions(), [], [], request, "", 0);

    /// <summary>Makes the command line of no arguments, which prints the usage on standard error.</summary>
    /// <returns>The command line.</returns>
    public static MillerCommandLine ForUsage()
        => new(MillerCommandLineOutcome.Usage, new MillerOptions(), [], [], "", "", 1);

    /// <summary>Makes a command line whose verb printed its help.</summary>
    /// <param name="exitCode">The exit code the verb asked for.</param>
    /// <returns>The command line.</returns>
    public static MillerCommandLine ForVerbExit(int exitCode)
        => new(MillerCommandLineOutcome.VerbExited, new MillerOptions(), [], [], "", "", exitCode);

    /// <summary>Makes a command line that fails.</summary>
    /// <param name="errorMessage">The whole message, without a final newline.</param>
    /// <returns>The command line.</returns>
    public static MillerCommandLine ForError(string errorMessage)
        => new(MillerCommandLineOutcome.Error, new MillerOptions(), [], [], "", errorMessage, 1);
}
