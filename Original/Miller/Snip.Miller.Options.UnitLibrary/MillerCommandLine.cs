namespace Snip.Miller.Options;

/// <summary>A parsed Miller command line: the options, the verb chain, and what to do with them.</summary>
/// <param name="Outcome">What the command line asks for.</param>
/// <param name="Options">The options, from <c>.mlrrc</c> and the main flags.</param>
/// <param name="Verbs">The verb chain, split on <c>then</c>.</param>
/// <param name="TerminalArguments">For <see cref="MillerCommandLineOutcome.Terminal"/>, the terminal's name and its arguments.</param>
/// <param name="Request">For <see cref="MillerCommandLineOutcome.Information"/>, the flag that asked, such as <c>--version</c>.</param>
/// <param name="ErrorMessage">For <see cref="MillerCommandLineOutcome.Error"/>, the whole message, and for <see cref="MillerCommandLineOutcome.Usage"/> the usage; each without a final newline, for standard error.</param>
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
    /// <summary>Gets the argument that no main flag is, when that is the error; <see langword="null"/> otherwise.</summary>
    public string? UnknownFlag { get; init; }

    /// <summary>Gets the word that no verb is named, when that is the error; <see langword="null"/> otherwise.</summary>
    public string? UnknownVerb { get; init; }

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
    /// <param name="options">The options the main flags before it set; <c>.mlrrc</c> is not read yet.</param>
    /// <param name="request">The flag that asked.</param>
    /// <returns>The command line.</returns>
    public static MillerCommandLine ForInformation(MillerOptions options, string request)
        => new(MillerCommandLineOutcome.Information, options, [], [], request, "", 0);

    /// <summary>
    /// Miller 6.24.0's main usage, without its final newline: <c>mlr</c> with no arguments
    /// prints it on standard error and exits 1, and <c>mlr --help</c> prints it on standard
    /// output (both measured from the pinned binary).
    /// </summary>
    public const string MainUsage =
        "Usage: mlr [flags] [verb] [verb-dependent options ...] {zero or more file names}\n"
        + "\n"
        + "If no verb is given, \"cat\" is used, which is handy for format conversions, e.g.\n"
        + "  mlr --c2j < example.csv\n"
        + "\n"
        + "If zero file names are provided, standard input is read, e.g.\n"
        + "  mlr --csv sort -f shape example.csv\n"
        + "\n"
        + "Output of one verb may be chained as input to another using \"then\", e.g.\n"
        + "  mlr --csv stats1 -a min,mean,max -f quantity then sort -f color example.csv\n"
        + "\n"
        + "Please see 'mlr help topics' for more information.\n"
        + "Please also see https://miller.readthedocs.io";

    /// <summary>
    /// Makes the command line of no arguments, which prints <see cref="MainUsage"/> (carried as
    /// its <see cref="ErrorMessage"/>) on standard error and exits 1.
    /// </summary>
    /// <returns>The command line.</returns>
    public static MillerCommandLine ForUsage()
        => new(MillerCommandLineOutcome.Usage, new MillerOptions(), [], [], "", MainUsage, 1);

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
