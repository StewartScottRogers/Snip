using System.Text.RegularExpressions;
using Snip.Conformance.PseudoTerminal;

namespace Snip.Conformance.Gdu;

/// <summary>One run of <see cref="GduLaunch"/>.</summary>
/// <param name="Terminal">What the program showed, and how it ended.</param>
/// <param name="Records">
/// What each stand-in wrote down, in order, a character for each byte: its command line with a zero byte after each argument, its
/// directory, where its three streams lead, and the line it read; <c>|</c> stands between them.
/// </param>
internal sealed partial record GduLaunchResult(PtyResult Terminal, IReadOnlyList<string> Records)
{
    /// <summary>Gives the record a stand-in is to write.</summary>
    /// <param name="commandLine">Its path and arguments, a character for each byte.</param>
    /// <param name="directory">Its directory.</param>
    /// <param name="stream">Where each of its three streams leads.</param>
    /// <param name="typed">The line it read.</param>
    /// <returns>The record.</returns>
    public static string RecordOf(string[] commandLine, string directory, string stream, string typed = "") =>
        $"/bin/sh\0{string.Concat(commandLine.Select(argument => argument + "\0"))}|{directory}\0|{stream}\n{stream}\n{stream}|{typed}";

    /// <summary>Gives the records with the number of the pseudo-terminal, which differs by run, left out.</summary>
    /// <returns>The records, with <c>/dev/pts/N</c> for the terminal.</returns>
    public string[] RecordsOnAnyTerminal() => [.. Records.Select(record => TerminalPath().Replace(record, "/dev/pts/N"))];

    [GeneratedRegex("(?<=[|\n])/dev/pts/[0-9]+(?=[|\n])", RegexOptions.CultureInvariant)]
    private static partial Regex TerminalPath();
}
