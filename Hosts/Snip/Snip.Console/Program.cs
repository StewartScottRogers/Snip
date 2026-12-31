using System.Text;
using Snip.Cli;
using Snip.Command.Abstractions;
using Snip.Composition;
using Snip.ProgramStart;
using Snip.StandardStreams;

namespace Snip.Console;

/// <summary>The <c>snip</c> executable.</summary>
public static class Program
{
    // The commands whose upstream makes a Windows console act on escape sequences. fzf does so only for its finder, which sets the
    // terminal up itself; duff and csvkit have no Windows release to measure, and neither writes colours (ADR-0450).
    private static readonly string[] CommandsWhoseEscapesAct = ["find", "search", "disk", "list", "view", "json", "data"];

    // UTF-8 without a byte order mark, as the upstreams read and write (ADR-0141).
    private static readonly UTF8Encoding Utf8WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Runs one <c>snip</c> command line against the process's standard streams.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code.</returns>
    public static int Main(string[] args)
    {
        ChildExitSignal.StopIgnoring();
        ProcessStandardStreams.ReplaceConsoleOffWindows();

        // Before the escapes are looked after: that wraps the writers put in place here.
        WindowsConsoleStreams.WriteAsUtf16();
        if (EscapesActFor(args))
        {
            ProcessStandardStreams.MakeWindowsConsoleActOnEscapes();
        }

        // After them, so that the writers noted are the ones the commands are given.
        ProcessStandardStreams.NoteTerminalWriters();
        TextReader input = Utf8ReaderWhenRedirected(System.Console.IsInputRedirected, ProcessStandardStreams.OpenInput, System.Console.In);
        TextWriter output = Utf8WriterWhenRedirected(System.Console.IsOutputRedirected, ProcessStandardStreams.OpenOutputReportingGoneReader, System.Console.Out);
        TextWriter error = Utf8WriterWhenRedirected(System.Console.IsErrorRedirected, ProcessStandardStreams.OpenError, System.Console.Error);
        SnipInvocation invocation = new(args, input, output, error, CancellationToken.None);
        return RunUnlessRefused(
            UnreadableNames.RefusalInThisProcess(args),
            error,
            () => RunWhileOutputIsWritten(args, error, () => RunWhileOutputIsRead(() => SnipCli.Run(CommandCatalogue.All, invocation))));
    }

    /// <summary>
    /// Runs a command, and when standard output cannot be written, as on a full disk, ends it with what its upstream writes and
    /// exits with (ADR-0598).
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="error">Standard error.</param>
    /// <param name="run">Runs the command and returns its exit code.</param>
    /// <returns>The command's exit code, or the upstream's for output that cannot be written.</returns>
    internal static int RunWhileOutputIsWritten(string[] args, TextWriter error, Func<int> run)
    {
        try
        {
            return run();
        }
        catch (OutputWriteFailedException failure)
        {
            UnwritableOutput answer = UnwritableOutput.For(args, failure);
            WriteIfItCanBe(error, answer.Message);
            return answer.ExitCode;
        }
    }

    // Standard error may be on the same full disk.
    private static void WriteIfItCanBe(TextWriter error, string message)
    {
        try
        {
            error.Write(message);
        }
        catch (IOException)
        {
            // There is nowhere left to say it.
        }
    }

    /// <summary>Runs a command line, or says why it is refused and runs nothing.</summary>
    /// <param name="refusal">Why it is refused, or <see langword="null"/>.</param>
    /// <param name="error">Standard error.</param>
    /// <param name="run">Runs the command and returns its exit code.</param>
    /// <returns>The command's exit code, or 2 when it was refused.</returns>
    internal static int RunUnlessRefused(string? refusal, TextWriter error, Func<int> run)
    {
        if (refusal is null)
        {
            return run();
        }

        error.WriteLine(refusal);
        return SnipExitCodes.UsageError;
    }

    /// <summary>Tells whether a Windows console is to act on the escape sequences that a command line writes.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns><see langword="true"/> for a command whose upstream has it do so.</returns>
    internal static bool EscapesActFor(string[] args) => args.Length > 0 && CommandsWhoseEscapesAct.Contains(args[0]);

    /// <summary>
    /// Runs a command, ending it quietly with exit code 0 when a write finds that the program reading standard output has gone.
    /// A command whose upstream ends otherwise catches the exception itself (ADR-0192).
    /// </summary>
    /// <param name="run">Runs the command and returns its exit code.</param>
    /// <returns>The command's exit code, or 0 when it was ended.</returns>
    internal static int RunWhileOutputIsRead(Func<int> run)
    {
        try
        {
            return run();
        }
        catch (OutputReaderGoneException)
        {
            return SnipExitCodes.Success;
        }
    }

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
