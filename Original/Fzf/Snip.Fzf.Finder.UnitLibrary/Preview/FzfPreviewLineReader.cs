using System.Text;

namespace Snip.Fzf.Finder.Preview;

/// <summary>Reads a preview command's output as lines, each with its line feed, in as large batches as it arrives in.</summary>
/// <param name="onLines">Takes a batch; the next is read when its task ends, so a command that never stops printing cannot run ahead of the finder.</param>
internal sealed class FzfPreviewLineReader(Func<IReadOnlyList<string>, Task> onLines)
{
    private const int BufferSize = 64 * 1024;

    private readonly MemoryStream unfinished = new();

    /// <summary>Reads until the output ends. Text after the last line feed is a line too, also when the reading is cancelled.</summary>
    /// <param name="output">The command's output, UTF-8 (anything else shows as U+FFFD).</param>
    /// <param name="cancellationToken">Cancelled when the command is killed.</param>
    /// <returns>A task that ends with the output.</returns>
    public async Task ReadAsync(Stream output, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[BufferSize];
        try
        {
            int count;
            while ((count = await output.ReadAsync(buffer, cancellationToken)) > 0)
            {
                List<string> lines = TakeLines(buffer.AsSpan(0, count));
                if (lines.Count > 0)
                {
                    await onLines(lines).WaitAsync(cancellationToken);
                }
            }
        }
        finally
        {
            if (unfinished.Length > 0)
            {
                _ = onLines([TakeUnfinished()]);
            }
        }
    }

    private List<string> TakeLines(ReadOnlySpan<byte> bytes)
    {
        List<string> lines = [];
        for (int end = bytes.IndexOf((byte)'\n'); end >= 0; end = bytes.IndexOf((byte)'\n'))
        {
            unfinished.Write(bytes[..(end + 1)]);
            lines.Add(TakeUnfinished());
            bytes = bytes[(end + 1)..];
        }

        unfinished.Write(bytes);
        return lines;
    }

    private string TakeUnfinished()
    {
        string line = Encoding.UTF8.GetString(unfinished.GetBuffer(), 0, (int)unfinished.Length);
        unfinished.SetLength(0);
        return line;
    }
}
