using System.Diagnostics.CodeAnalysis;
using System.Text;
using Snip.Cancellation;
using Snip.Miller.Records;
using Snip.StandardStreams;

namespace Snip.Miller;

/// <summary>
/// Makes a run read and write its standard streams as mlr does, without losing a byte that is not UTF-8 (<see cref="MillerTextEncoding"/>, ADR-0420).
/// The executable gives every command readers and writers that turn such a byte into U+FFFD; the streams under them have the bytes.
/// </summary>
internal static class MillerByteStreams
{
    /// <summary>Gives the reader of standard input that keeps every byte.</summary>
    /// <param name="given">The run's reader, of which nothing has been read.</param>
    /// <returns>Another reader of the same stream when <paramref name="given"/> reads UTF-8 from one, else <paramref name="given"/>, whose text has no bytes.</returns>
    public static TextReader Input(TextReader given)
    {
        Stream? stream = given is StreamReader { CurrentEncoding: UTF8Encoding } reader ? reader.BaseStream : TerminalInput(given);
        return stream is null ? given : new StreamReader(stream, MillerTextEncoding.Instance, detectEncodingFromByteOrderMarks: false);
    }

    /// <summary>Gives the writer of standard output or standard error that writes every byte as it was read.</summary>
    /// <param name="given">The run's writer.</param>
    /// <param name="calls">Makes the writes stop when the run is cancelled.</param>
    /// <returns>
    /// Another writer to the same stream, flushed after every write, when <paramref name="given"/> writes UTF-8 to one. Else a writer that gives
    /// <paramref name="given"/> text, with U+FFFD for each such byte: the .NET API, the MCP server and the Windows console take no bytes.
    /// </returns>
    public static TextWriter Output(TextWriter given, CancellableCalls calls)
    {
        given.Flush();
        Stream? stream = given is StreamWriter { Encoding: UTF8Encoding } writer ? writer.BaseStream : TerminalOutput(given);
        return stream is null ? new WellFormedTextWriter(calls.Watch(given)) : calls.Watch(new StreamWriter(stream, MillerTextEncoding.Instance) { AutoFlush = true });
    }

    [ExcludeFromCodeCoverage(Justification = "Only off Windows, where a terminal takes bytes; coverage is measured on Windows only.")]
    private static Stream? TerminalInput(TextReader given) =>
        !OperatingSystem.IsWindows() && ReferenceEquals(given, Console.In) ? ProcessStandardStreams.OpenInput() : null;

    [ExcludeFromCodeCoverage(Justification = "Only off Windows, where a terminal takes bytes; coverage is measured on Windows only.")]
    private static Stream? TerminalOutput(TextWriter given)
    {
        if (OperatingSystem.IsWindows())
        {
            return null;
        }

        return ReferenceEquals(given, Console.Out) ? ProcessStandardStreams.OpenOutput()
            : ReferenceEquals(given, Console.Error) ? ProcessStandardStreams.OpenError()
            : null;
    }

    /// <summary>Gives the caller's writer the text with U+FFFD in place of each byte that is not UTF-8. A surrogate pair may come in two writes.</summary>
    private sealed class WellFormedTextWriter(TextWriter output) : TextWriter
    {
        private bool endedInsideAPair;

        public override Encoding Encoding => output.Encoding;

        public override void Flush() => output.Flush();

        public override void Write(char value)
        {
            output.Write(MillerTextEncoding.IsLoneByte(value) && !this.endedInsideAPair ? '\uFFFD' : value);
            this.endedInsideAPair = char.IsHighSurrogate(value);
        }

        public override void Write(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            if (this.endedInsideAPair)
            {
                this.Write(value[0]);
                value = value[1..];
            }

            output.Write(MillerTextEncoding.WithoutLoneBytes(value));
            this.endedInsideAPair = value.Length > 0 && char.IsHighSurrogate(value[^1]);
        }
    }
}
