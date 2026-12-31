namespace Snip.Diff.Comparison;

/// <summary>
/// The lines of one file, kept as its bytes and where each line starts. A line holds its newline, so a last line without one is
/// not equal to the same text with one.
/// </summary>
public sealed class LineSet
{
    private readonly byte[] content;
    private readonly int[] starts;

    private LineSet(byte[] content, int[] starts)
    {
        this.content = content;
        this.starts = starts;
    }

    /// <summary>Gets the number of lines.</summary>
    public int Count => starts.Length - 1;

    /// <summary>Gives the bytes of one line, its newline included.</summary>
    /// <param name="index">The line, from 0.</param>
    /// <returns>The bytes.</returns>
    public ReadOnlyMemory<byte> this[int index] => content.AsMemory(starts[index], starts[index + 1] - starts[index]);

    /// <summary>Splits a file's bytes after each newline. A CR is part of its line.</summary>
    /// <param name="content">The bytes, which the set keeps and reads later.</param>
    /// <returns>The lines.</returns>
    public static LineSet Split(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        List<int> starts = [0];
        for (int start = 0; start < content.Length;)
        {
            int newline = content.AsSpan(start).IndexOf((byte)'\n');
            start = newline < 0 ? content.Length : start + newline + 1;
            starts.Add(start);
        }

        return new LineSet(content, [.. starts]);
    }

    /// <summary>Tells whether a line ends with a newline; only a last line can be without.</summary>
    /// <param name="index">The line, from 0.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public bool EndsWithNewline(int index) => content[starts[index + 1] - 1] == (byte)'\n';
}
