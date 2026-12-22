using System.Text;
using Snip.Cli;
using Snip.Command.Abstractions;
using Snip.Composition;
using Snip.StandardStreams;

namespace Snip.Console;

/// <summary>The <c>snip</c> executable.</summary>
public static class Program
{
    // UTF-8 without a byte order mark, as the upstreams read and write (ADR-0141).
    private static readonly UTF8Encoding Utf8WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Runs one <c>snip</c> command line against the process's standard streams.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code.</returns>
    public static int Main(string[] args)
    {
        ProcessStandardStreams.ReplaceConsoleOffWindows();
        TextReader input = Utf8ReaderWhenRedirected(System.Console.IsInputRedirected, ProcessStandardStreams.OpenInput, System.Console.In);
        TextWriter output = Utf8WriterWhenRedirected(System.Console.IsOutputRedirected, ProcessStandardStreams.OpenOutput, System.Console.Out);
        TextWriter error = Utf8WriterWhenRedirected(System.Console.IsErrorRedirected, ProcessStandardStreams.OpenError, System.Console.Error);
        return SnipCli.Run(CommandCatalogue.All, InvocationOf(args, input, output, error));
    }

    /// <summary>The run of a command line typed at a terminal, or by a script: the one host whose terminal a command may take over (ADR-0185).</summary>
    /// <param name="arguments">The command-line arguments.</param>
    /// <param name="input">Standard input.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The invocation.</returns>
    internal static SnipInvocation InvocationOf(string[] arguments, TextReader input, TextWriter output, TextWriter error) =>
        new(arguments, input, output, error, CancellationToken.None) { MayUseTerminal = true };

    /// <summary>
    /// Reads a redirected standard input as UTF-8, whatever the console's code page; input from the
    /// console itself stays with the console's own reader.
    /// </summary>
    /// <param name="isRedirected">Whether standard input is a file or pipe rather than the console.</param>
    /// <param name="openStandardInput">Opens the raw standard input stream.</param>
    /// <param name="consoleReader">The console's own reader.</param>
    /// <returns>The reader the command reads standard input from.</returns>
    internal static TextReader Utf8ReaderWhenRedirected(bool isRedirected, Func<Stream> openStandardInput, TextReader consoleReader) =>
        isRedirected
            ? new StreamReader(openStandardInput(), Utf8WithoutByteOrderMark, detectEncodingFromByteOrderMarks: false)
            : consoleReader;

    /// <summary>
    /// Writes a redirected standard output or error as UTF-8 without a byte order mark, flushing
    /// every write as the console's writer does; output to the console itself stays with the
    /// console's own writer.
    /// </summary>
    /// <param name="isRedirected">Whether the stream is a file or pipe rather than the console.</param>
    /// <param name="openStandardStream">Opens the raw standard output or error stream.</param>
    /// <param name="consoleWriter">The console's own writer.</param>
    /// <returns>The writer the command writes the stream through.</returns>
    internal static TextWriter Utf8WriterWhenRedirected(bool isRedirected, Func<Stream> openStandardStream, TextWriter consoleWriter) =>
        isRedirected
            ? new StreamWriter(openStandardStream(), Utf8WithoutByteOrderMark) { AutoFlush = true }
            : consoleWriter;
}
