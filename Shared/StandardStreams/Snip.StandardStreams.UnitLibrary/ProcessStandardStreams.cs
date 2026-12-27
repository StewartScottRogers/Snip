using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;

namespace Snip.StandardStreams;

/// <summary>
/// The process's standard streams, without .NET's own terminal set-up. Off Windows, <see cref="Console"/> sets the terminal up for
/// .NET when its reader or a writer is first asked for, or a stream of it is first written to, even when that is a file, and sends
/// the terminal the terminfo string <c>keypad_xmit</c> (<c>ESC[?1h ESC=</c>). No upstream writes that, and it changes what the cursor
/// keys send to a shell afterwards. These streams read and write the descriptors themselves (ADR-0185).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Only chooses the real standard streams by platform; DescriptorStreamTests cover the stream.")]
public static class ProcessStandardStreams
{
    // As the upstreams read and write, whatever the locale says (ADR-0141).
    private static readonly UTF8Encoding Utf8WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

    // The streams under Console.Out and Console.Error once they are replaced off Windows; .NET hides them behind a writer of its own.
    private static Stream? consoleOutput;
    private static Stream? consoleError;

    // Windows' redirected standard error is a stream of Console's own type, so those opened here are noted to be known again.
    private static readonly ConditionalWeakTable<Stream, object> RedirectedWindowsErrors = [];

    // The writers of this process's terminal, noted by the snip executable.
    private static TextWriter? terminalOutput;
    private static TextWriter? terminalError;

    /// <summary>Opens standard input.</summary>
    /// <returns>The stream, unbuffered; disposing it leaves standard input open.</returns>
    public static Stream OpenInput() =>
        OperatingSystem.IsWindows() ? Console.OpenStandardInput() : new DescriptorStream(UnixStandardDescriptor.Input, FileAccess.Read);

    /// <summary>Opens standard output, dropping what is written once the program reading the pipe has gone.</summary>
    /// <returns>The stream, unbuffered; disposing it leaves standard output open.</returns>
    public static Stream OpenOutput() =>
        OperatingSystem.IsWindows() ? Console.OpenStandardOutput() : new DescriptorStream(UnixStandardDescriptor.Output, FileAccess.Write);

    /// <summary>Opens standard output so that a write tells when the program reading the pipe has gone (ADR-0191).</summary>
    /// <returns>
    /// The stream, unbuffered; every write to it once the reader has gone throws <see cref="OutputReaderGoneException"/>. Disposing it
    /// leaves standard output open.
    /// </returns>
    public static Stream OpenOutputReportingGoneReader()
    {
        if (!OperatingSystem.IsWindows())
        {
            return new DescriptorStream(UnixStandardDescriptor.Output, FileAccess.Write, reportsGoneReader: true);
        }

        if (!Console.IsOutputRedirected)
        {
            return Console.OpenStandardOutput(); // The console itself, which has no reader to go.
        }

        return WindowsStandardDescriptor.FindOutput() is { } output
            ? new DescriptorStream(output, FileAccess.Write, reportsGoneReader: true)
            : Stream.Null;
    }

    /// <summary>Tells whether a writer writes to the process's own standard output, be it a terminal, a file or a pipe.</summary>
    /// <param name="writer">The writer.</param>
    /// <returns>
    /// <see langword="true"/> for the console's own writer and for a <see cref="StreamWriter"/> over a stream opened here; never for a writer of
    /// the caller's own, as the .NET API and the MCP server give a command.
    /// </returns>
    public static bool IsWrittenToBy(TextWriter writer) =>
        writer is StreamWriter { BaseStream: DescriptorStream } || ReferenceEquals(writer, Console.Out);

    /// <summary>
    /// Finds the stream of the process under a writer, so that bytes can be written to it. The writer is to be flushed first. A writer to
    /// a Windows console has none: a console takes text.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <returns>
    /// The stream of a <see cref="StreamWriter"/> over one opened here, or of the console writers <see cref="ReplaceConsoleOffWindows"/> put in
    /// place; <see langword="null"/> for any other writer, such as one of the caller's own that the .NET API or the MCP server gives a command.
    /// </returns>
    public static Stream? FindStreamOf(TextWriter writer)
    {
        if (writer is StreamWriter { BaseStream: Stream stream } && (stream is DescriptorStream || RedirectedWindowsErrors.TryGetValue(stream, out _)))
        {
            return stream;
        }

        // Console.Out and Console.Error are not asked for until they are replaced: .NET would set the terminal up.
        return consoleOutput is null ? null
            : ReferenceEquals(writer, Console.Out) ? consoleOutput
            : ReferenceEquals(writer, Console.Error) ? consoleError
            : null;
    }

    /// <summary>Opens standard error, dropping what is written once the program reading the pipe has gone.</summary>
    /// <returns>The stream, unbuffered; disposing it leaves standard error open.</returns>
    public static Stream OpenError()
    {
        if (!OperatingSystem.IsWindows())
        {
            return new DescriptorStream(UnixStandardDescriptor.Error, FileAccess.Write);
        }

        Stream error = Console.OpenStandardError();
        if (Console.IsErrorRedirected)
        {
            RedirectedWindowsErrors.Add(error, error);
        }

        return error;
    }

    /// <summary>
    /// Notes the writers <see cref="Console"/> has now for standard output and error where they are a terminal, so that
    /// <see cref="TryHandToProgram(TextWriter)"/> knows them. Only the <c>snip</c> executable calls it, once it has put its own writers
    /// in place (ADR-0506).
    /// </summary>
    public static void NoteTerminalWriters()
    {
        // Asking whether a stream is redirected writes nothing to the terminal, and Console.Out is asked for only once it is replaced.
        terminalOutput = Console.IsOutputRedirected ? null : Console.Out;
        terminalError = Console.IsErrorRedirected ? null : Console.Error;
    }

    /// <summary>
    /// Tells whether a program started now can be given this process's own standard stream under <paramref name="writer"/> in place of a
    /// pipe, because that stream is a terminal. When it can, the writer is flushed, and a Windows console's standard output is set to
    /// act on the escape sequences the program writes (ADR-0506).
    /// </summary>
    /// <param name="writer">A command's standard output or error.</param>
    /// <returns>
    /// <see langword="false"/> for a file, a pipe, and a writer of the caller's own, as the .NET API and the MCP server give.
    /// </returns>
    public static bool TryHandToProgram(TextWriter writer) =>
        TryHandToProgram(writer, terminalOutput, terminalError, WindowsConsoleEscapes.EnableOnOutput);

    internal static bool TryHandToProgram(TextWriter writer, TextWriter? outputTerminal, TextWriter? errorTerminal, Action enableEscapesOnOutput)
    {
        ArgumentNullException.ThrowIfNull(writer);
        bool isOutput = ReferenceEquals(writer, outputTerminal);
        if (!isOutput && !ReferenceEquals(writer, errorTerminal))
        {
            return false;
        }

        writer.Flush();
        if (isOutput)
        {
            enableEscapesOnOutput();
        }

        return true;
    }

    /// <summary>
    /// Off Windows, puts a reader and writers over these streams in place of <see cref="Console.In"/>, <see cref="Console.Out"/> and
    /// <see cref="Console.Error"/>, so that nothing in the process that asks for one makes .NET set the terminal up. A terminal
    /// still gives its input line by line, because the terminal itself does that. On Windows it does nothing.
    /// </summary>
    public static void ReplaceConsoleOffWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        Console.SetIn(new StreamReader(OpenInput(), Utf8WithoutByteOrderMark, detectEncodingFromByteOrderMarks: false));
        (consoleOutput, consoleError) = (OpenOutput(), OpenError());
        Console.SetOut(new StreamWriter(consoleOutput, Utf8WithoutByteOrderMark) { AutoFlush = true });
        Console.SetError(new StreamWriter(consoleError, Utf8WithoutByteOrderMark) { AutoFlush = true });
    }

    /// <summary>
    /// Makes a Windows console on standard output or error act on escape sequences from the first one written to
    /// <see cref="Console.Out"/> or <see cref="Console.Error"/>, which this replaces. Does nothing off Windows, and leaves a redirected
    /// stream alone. Only the <c>snip</c> executable calls it: a console is not the .NET API's or the MCP server's to change (ADR-0450).
    /// </summary>
    public static void MakeWindowsConsoleActOnEscapes()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        if (!Console.IsOutputRedirected)
        {
            Console.SetOut(new FirstEscapeWriter(Console.Out, WindowsConsoleEscapes.EnableOnOutput));
        }

        if (!Console.IsErrorRedirected)
        {
            Console.SetError(new FirstEscapeWriter(Console.Error, WindowsConsoleEscapes.EnableOnError));
        }
    }
}
