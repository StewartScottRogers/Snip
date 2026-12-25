using System.Text;
using Snip.Cancellation;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>Reads a run's standard input as bytes, as they arrive (ADR-0432). Under a <see cref="StreamReader"/> they are the stream's own; any
/// other reader (the console's own, the .NET API's, the MCP server's) has text, which is read as UTF-8.</summary>
/// <param name="invocation">The standard streams. Nothing has been read from the input as text.</param>
/// <param name="calls">The run's calls that may wait.</param>
/// <param name="windows">Whether to give Windows' error texts.</param>
internal sealed class StandardInputBytes(SnipInvocation invocation, CancellableCalls calls, bool windows)
{
    private readonly TextReader input = invocation.Input is StreamReader ? invocation.Input : calls.Watch(invocation.Input);
    private readonly Encoder encoder = Encoding.UTF8.GetEncoder();

    /// <summary>Reads what has arrived, or waits for it. What the run has printed is flushed first, so that it shows while the run waits.</summary>
    /// <param name="buffer">Where the bytes go, from its start.</param>
    /// <returns>How many bytes were read; 0 at the end.</returns>
    /// <exception cref="BatErrorException">The input cannot be read.</exception>
    /// <exception cref="IOException">The output cannot be written.</exception>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public int Read(byte[] buffer)
    {
        invocation.Output.Flush();
        try
        {
            return input is StreamReader reader ? calls.Call(() => ReadStream(reader.BaseStream, buffer)) : ReadText(buffer);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new BatErrorException(SystemErrorText.Of(error, windows));
        }
    }

    // A stream that can stop a read when the run is cancelled is told to, so that no thread stays behind on it. The wait is on the thread of
    // CancellableCalls, which the run leaves behind when the stream cannot.
    private int ReadStream(Stream stream, byte[] buffer) => calls.Cancellation.CanBeCanceled
        ? stream.ReadAsync(buffer, calls.Cancellation).AsTask().GetAwaiter().GetResult()
        : stream.Read(buffer);

    private int ReadText(byte[] buffer)
    {
        // One character less than the most that surely fit, for the half a character the encoder may hold.
        char[] text = new char[(buffer.Length / Encoding.UTF8.GetMaxByteCount(0)) - 1];
        int read;
        int count;
        do
        {
            read = input.Read(text, 0, text.Length);
            count = encoder.GetBytes(text.AsSpan(0, read), buffer, flush: read == 0);
        }
        while (count == 0 && read > 0);
        return count;
    }
}
