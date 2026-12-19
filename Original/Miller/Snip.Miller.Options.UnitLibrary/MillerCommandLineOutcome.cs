namespace Snip.Miller.Options;

/// <summary>What a Miller command line asks for.</summary>
public enum MillerCommandLineOutcome
{
    /// <summary>Run the verb chain over the input.</summary>
    Run,

    /// <summary>Run a terminal such as <c>help</c> or <c>version</c> with <see cref="MillerCommandLine.TerminalArguments"/>.</summary>
    Terminal,

    /// <summary>Print what <see cref="MillerCommandLine.Request"/> names (<c>--help</c>, <c>--version</c>, <c>-l</c>, <c>--list-color-names</c>, ...) and exit 0.</summary>
    Information,

    /// <summary>No arguments: print <see cref="MillerCommandLine.ErrorMessage"/>, the main usage, on standard error and exit 1.</summary>
    Usage,

    /// <summary>A verb printed its own help; exit with <see cref="MillerCommandLine.ExitCode"/>.</summary>
    VerbExited,

    /// <summary>Write <see cref="MillerCommandLine.ErrorMessage"/> to standard error and exit 1.</summary>
    Error,
}
