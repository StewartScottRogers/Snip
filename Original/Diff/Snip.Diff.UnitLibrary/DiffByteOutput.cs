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

    // Where what is held goes while a comparison is paginated, and the reader of pr's bytes for a writer that takes text.
    private DiffPage? page;
    private readonly Decoder pageText = Encoding.UTF8.GetDecoder();

    /// <summary>Sends what is written from now to <paramref name="next"/>, until <see cref="LeavePage"/>.</summary>
    /// <param name="next">The page.</param>
    public void EnterPage(DiffPage next)
    {
        Flush();
        page = next;
    }

    /// <summary>Ends the page's input and waits for it.</summary>
    /// <param name="startEmpty">Whether its program is run even when nothing was written.</param>
    public void FinishPage(bool startEmpty)
    {
        Flush();
        page!.Finish(startEmpty);
    }

    /// <summary>Writes to the run's output again; what was held for a page that did not finish is dropped.</summary>
    public void LeavePage()
    {
        page = null;
        held.SetLength(0);
    }

    /// <summary>Passes a paginating program's bytes to the run's output as they are.</summary>
    /// <param name="block">The bytes.</param>
    /// <param name="count">How many of them.</param>
    public void Deliver(byte[] block, int count)
    {
        if (stream is null)
        {
            // A character may be cut between two blocks, so the decoder keeps its first bytes.
            char[] text = new char[Encoding.UTF8.GetMaxCharCount(count)];
            writer.Write(text, 0, pageText.GetChars(block, 0, count, text, 0));
        }
        else
        {
            stream.Write(block, 0, count);
            stream.Flush();
        }
    }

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
        if (page is not null)
        {
            if (!bytes.IsEmpty)
            {
                page.Write(bytes);
            }
        }
        else if (stream is null)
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
