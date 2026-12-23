using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>
/// Reads lines as gdu's viewer does (<c>newLineScanner</c>): one of more than 4096 bytes is cut into pieces of that length,
/// one of exactly 4096 is followed by an empty one, and the carriage return before a line feed is dropped. So a file that is
/// all one line needs no more memory than any other.
/// </summary>
/// <param name="text">The text.</param>
internal sealed class ViewedLineReader(Stream text)
{
    private const int LongestLine = 4096;

    private readonly byte[] buffer = new byte[LongestLine];
    private int start;
    private int end;
    private bool hasEnded;

    /// <summary>Gets why the text ended early, or <see langword="null"/>. What was read before is given as lines first.</summary>
    public ViewedFileException? Failure { get; private set; }

    /// <summary>Reads the next line.</summary>
    /// <param name="line">The line, each byte that is not UTF-8 as U+FFFD.</param>
    /// <returns>False at the end of the text.</returns>
    public bool TryRead([NotNullWhen(true)] out string? line)
    {
        int length = buffer.AsSpan(start, end - start).IndexOf((byte)'\n');
        while (length < 0 && !hasEnded && end - start < LongestLine)
        {
            int searched = end - start;
            Fill();
            length = buffer.AsSpan(start + searched, end - start - searched).IndexOf((byte)'\n');
            length = length < 0 ? length : length + searched;
        }

        line = length < 0 ? TakeRest() : TakeLine(length);
        return line is not null;
    }

    private string TakeLine(int length)
    {
        string line = Decode(WithoutReturn(buffer.AsSpan(start, length)));
        start += length + 1;
        return line;
    }

    // A piece cut from a long line keeps a carriage return at its end; the last line of the text does not.
    private string? TakeRest()
    {
        ReadOnlySpan<byte> rest = buffer.AsSpan(start, end - start);
        start = end;
        return rest.IsEmpty ? null : Decode(rest.Length == LongestLine ? rest : WithoutReturn(rest));
    }

    private void Fill()
    {
        buffer.AsSpan(start, end - start).CopyTo(buffer);
        end -= start;
        start = 0;
        try
        {
            int read = text.Read(buffer, end, LongestLine - end);
            end += read;
            hasEnded = read == 0;
        }
        catch (ViewedFileException failure)
        {
            Failure = failure;
            hasEnded = true;
        }
    }

    private static ReadOnlySpan<byte> WithoutReturn(ReadOnlySpan<byte> line) => line.EndsWith("\r"u8) ? line[..^1] : line;

    // .NET's own decoder makes one U+FFFD of several bytes, where Go makes one of each.
    private static string Decode(ReadOnlySpan<byte> bytes)
    {
        Span<char> decoded = stackalloc char[LongestLine];
        int count = 0;
        while (!bytes.IsEmpty)
        {
            if (Rune.DecodeFromUtf8(bytes, out Rune rune, out int length) == OperationStatus.Done)
            {
                count += rune.EncodeToUtf16(decoded[count..]);
            }
            else
            {
                decoded.Slice(count, length).Fill('\uFFFD');
                count += length;
            }

            bytes = bytes[length..];
        }

        return new string(decoded[..count]);
    }
}
