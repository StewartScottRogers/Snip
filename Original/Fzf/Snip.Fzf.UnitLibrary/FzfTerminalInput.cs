using System.Diagnostics.CodeAnalysis;
using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Fzf;

/// <summary>What the interactive finder needs to know of a run's standard input: whether it is a terminal, whose it is, and its bytes.</summary>
internal static class FzfTerminalInput
{
    /// <summary>
    /// Tells whether the run reads this process's own standard input. Only the <c>snip</c> executable does: it passes the
    /// console's reader, or a <see cref="StreamReader"/> over a file or pipe. The .NET API and the MCP server pass a text, and
    /// must not take over the terminal their process happens to have.
    /// </summary>
    /// <param name="input">The run's standard input.</param>
    /// <param name="consoleInput">The process's console input.</param>
    /// <returns>Whether the process's terminal is this run's to use.</returns>
    public static bool IsOfThisProcess(TextReader input, TextReader consoleInput) =>
        ReferenceEquals(input, consoleInput) || (input is StreamReader reader && !ReferenceEquals(reader.BaseStream, Stream.Null));

    /// <summary>Tells whether a run's standard input is a terminal, so that the candidates come from somewhere else.</summary>
    /// <param name="invocation">The run.</param>
    /// <returns><see langword="true"/> when it reads the process's console input and that is not redirected.</returns>
    [ExcludeFromCodeCoverage(Justification = "Reads the real console, which the test host redirects; FzfFinderModeTests inject the answer.")]
    public static bool IsTerminal(SnipInvocation invocation) =>
        ReferenceEquals(invocation.Input, Console.In) && !Console.IsInputRedirected;

    /// <summary>Opens the bytes of a run's standard input: those of the file or pipe as they are, or a text's as UTF-8.</summary>
    /// <param name="input">The run's standard input, not yet read.</param>
    /// <returns>The bytes.</returns>
    public static Stream OpenBytes(TextReader input) =>
        input is StreamReader reader ? reader.BaseStream : new MemoryStream(Encoding.UTF8.GetBytes(input.ReadToEnd()));
}
