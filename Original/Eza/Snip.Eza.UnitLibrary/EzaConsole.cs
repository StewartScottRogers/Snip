using System.Diagnostics.CodeAnalysis;
using Snip.Command.Abstractions;
using Snip.StandardStreams;

namespace Snip.Eza;

/// <summary>
/// Whether an invocation's streams are the process's own console streams and those are a terminal. Only the
/// <c>snip</c> executable passes the console's streams; the .NET API and the MCP server pass their own, which are
/// never a terminal.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Reads the real console, which the test host redirects; the commands' tests inject their own answers.")]
internal static class EzaConsole
{
    /// <summary>Returns whether standard input is a terminal.</summary>
    /// <param name="invocation">The invocation.</param>
    /// <returns><see langword="true"/> when the invocation reads the process's console input and it is not redirected.</returns>
    public static bool InputIsTerminal(SnipInvocation invocation) =>
        ReferenceEquals(invocation.Input, Console.In) && !Console.IsInputRedirected;

    /// <summary>Returns whether standard output is a terminal.</summary>
    /// <param name="invocation">The invocation.</param>
    /// <returns><see langword="true"/> when the invocation writes to the process's console output and it is not redirected.</returns>
    public static bool OutputIsTerminal(SnipInvocation invocation) =>
        ReferenceEquals(invocation.Output, Console.Out) && !Console.IsOutputRedirected;

    /// <summary>Returns whether standard error is a terminal.</summary>
    /// <param name="invocation">The invocation.</param>
    /// <returns><see langword="true"/> when the invocation writes errors to the process's console error stream and it is not redirected.</returns>
    public static bool ErrorIsTerminal(SnipInvocation invocation) =>
        ReferenceEquals(invocation.Error, Console.Error) && !Console.IsErrorRedirected;

    /// <summary>Returns the terminal's width.</summary>
    /// <param name="invocation">The invocation.</param>
    /// <returns>The terminal's width when the output is a terminal, otherwise <see langword="null"/>.</returns>
    public static ulong? TerminalWidth(SnipInvocation invocation) =>
        OutputIsTerminal(invocation) && ProcessTerminalWidth.OfStandardOutput() is int width ? (ulong)Math.Max(0, width) : null;
}
