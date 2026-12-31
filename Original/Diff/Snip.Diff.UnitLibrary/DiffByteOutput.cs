using System.Text;
using Snip.StandardStreams;

namespace Snip.Diff;

/// <summary>
/// Writes a run's results. A host's own standard output gets the bytes of the files' lines as they are; a writer that takes only
/// text, such as the .NET API's and the MCP server's, gets them read as UTF-8.
/// </summary>
internal sealed class DiffByteOutput
{
    private const int FlushedAt = 65536;

    private readonly TextWriter writer;
    private readonly Stream? stream;
    private readonly CancellationToken cancellation;
    private readonly MemoryStream held = new();

    public DiffByteOutput(TextWriter writer, CancellationToken cancellation)
    {
        this.writer = writer;
        this.cancellation = cancellation;
        stream = writer is StreamWriter own ? own.BaseStream : ProcessStandardStreams.FindStreamOf(writer);
        if (stream is not null)
        {
            writer.Flush();
        }
    }

    /// <summary>Gets a value indicating whether the results stay in memory: the writer takes text alone.</summary>
    public bool IsHeldInMemory => stream is null;

    /// <summary>Writes a file's bytes.</summary>
    /// <param name="bytes">The bytes.</param>
    public void Write(ReadOnlySpan<byte> bytes) => held.Write(bytes);

    /// <summary>Writes diff's own words.</summary>
    /// <param name="text">The words.</param>
    public void Write(string text) => Write(Encoding.UTF8.GetBytes(text));

    /// <summary>Passes on what is held once there is much of it. Call it after a whole line, so that no character is cut.</summary>
    public void EndLine()
    {
        if (held.Length >= FlushedAt)
        {
            Flush();
        }
    }

    /// <summary>Passes on everything held.</summary>
    public void Flush()
    {
        cancellation.ThrowIfCancellationRequested();
        ReadOnlySpan<byte> bytes = held.GetBuffer().AsSpan(0, (int)held.Length);
        if (stream is null)
        {
            writer.Write(Encoding.UTF8.GetString(bytes));
        }
        else
        {
            stream.Write(bytes);
            stream.Flush();
        }

        held.SetLength(0);
    }
}
