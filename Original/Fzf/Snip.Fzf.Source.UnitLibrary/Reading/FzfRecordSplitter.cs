using System.Buffers;

namespace Snip.Fzf.Source.Reading;

/// <summary>
/// Cuts bytes that arrive in pieces into records, as fzf 0.76.0's <c>Reader.feed</c> (<c>src/reader.go</c>) does: a
/// record ends at each delimiter, a record split across pieces is joined, its bytes are kept as read (invalid UTF-8
/// included), and a final record without a delimiter is kept unless it is empty.
/// </summary>
/// <remarks>
/// fzf checks for the carriage return only within the piece that holds the delimiter, so on Windows a CR LF split
/// across two reads keeps its CR. This splitter drops it after joining, so a record never depends on where the stream's
/// reads happened to break.
/// </remarks>
/// <param name="delimiter">The byte that ends a record.</param>
/// <param name="trimsCarriageReturn">Whether a carriage return before the delimiter is dropped.</param>
public sealed class FzfRecordSplitter(byte delimiter, bool trimsCarriageReturn)
{
    private readonly ArrayBufferWriter<byte> unfinished = new();

    /// <summary>Gets how many bytes of a record without its delimiter yet are waiting for the next piece.</summary>
    public int UnfinishedLength => unfinished.WrittenCount;

    /// <summary>Cuts the records that <paramref name="piece"/> finishes and keeps the rest for the next piece.</summary>
    /// <param name="piece">The next bytes read.</param>
    /// <param name="records">Receives each finished record, without its delimiter, in input order.</param>
    public void Split(ReadOnlySpan<byte> piece, ICollection<byte[]> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        ReadOnlySpan<byte> rest = piece;
        int end = rest.IndexOf(delimiter);
        while (end >= 0)
        {
            records.Add(Finish(rest[..end]));
            rest = rest[(end + 1)..];
            end = rest.IndexOf(delimiter);
        }

        unfinished.Write(rest);
    }

    /// <summary>Takes the last record once the stream has ended without a delimiter after it.</summary>
    /// <returns>The record, or <see langword="null"/> when nothing follows the last delimiter.</returns>
    public byte[]? TakeLast()
    {
        if (unfinished.WrittenCount == 0)
        {
            return null;
        }

        byte[] last = unfinished.WrittenSpan.ToArray();
        unfinished.ResetWrittenCount();
        return last;
    }

    private byte[] Finish(ReadOnlySpan<byte> ending)
    {
        byte[] record = Join(ending);
        return trimsCarriageReturn && record.Length > 0 && record[^1] == (byte)'\r' ? record[..^1] : record;
    }

    private byte[] Join(ReadOnlySpan<byte> ending)
    {
        if (unfinished.WrittenCount == 0)
        {
            return ending.ToArray();
        }

        unfinished.Write(ending);
        byte[] joined = unfinished.WrittenSpan.ToArray();
        unfinished.ResetWrittenCount();
        return joined;
    }
}
