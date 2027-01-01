namespace Snip.Bat.Pager;

/// <summary>Starts pagers, as a seam: unit tests give a fake, so none starts a process.</summary>
internal interface IPagerProcesses
{
    /// <summary>Whether a path names a file that can be started.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    bool IsProgram(string path);

    /// <summary>Whether a writer is the process's own standard output and that is a terminal.</summary>
    /// <param name="output">The writer.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    bool IsTerminal(TextWriter output);

    /// <summary>Runs a program with <c>--version</c>.</summary>
    /// <param name="programName">The program as given, its name on Linux and macOS.</param>
    /// <param name="programPath">The program's path.</param>
    /// <returns>What it answered, or <see langword="null"/> when it could not be started.</returns>
    PagerVersionAnswer? AskVersion(string programName, string programPath);

    /// <summary>Starts a pager.</summary>
    /// <param name="commandLine">The program and its arguments.</param>
    /// <param name="output">Where its standard output goes.</param>
    /// <param name="error">Where its standard error goes.</param>
    /// <param name="cancellation">Ends the pager when it is cancelled.</param>
    /// <returns>The running pager, or <see langword="null"/> when it could not be started.</returns>
    IPagerProcess? Start(PagerCommandLine commandLine, TextWriter output, TextWriter error, CancellationToken cancellation);
}
