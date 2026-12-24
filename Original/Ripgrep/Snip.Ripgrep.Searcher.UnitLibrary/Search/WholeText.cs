using System.Buffers;
using System.Text;
using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>Everything searched in one file, in memory as bytes and as the text the matcher reads.</summary>
internal sealed class WholeText
{
    private readonly char terminator;
    private int mappedCharacter;
    private int mappedByte;

    /// <summary>Decodes the bytes.</summary>
    /// <param name="bytes">The bytes searched.</param>
    /// <param name="terminator">The byte that ends a line.</param>
    public WholeText(ReadOnlyMemory<byte> bytes, byte terminator)
    {
        Bytes = bytes;
        Searched = SearchedText.Decode(bytes.Span);
        this.terminator = (char)terminator;
    }

    /// <summary>The bytes.</summary>
    public ReadOnlyMemory<byte> Bytes { get; }

    /// <summary>The text as the matcher reads it.</summary>
    public SearchedText Searched { get; }

    /// <summary>The text's length in UTF-16 code units, which is how every position is counted.</summary>
    public int Length => Characters.Length;

    /// <summary>Reads everything into memory.</summary>
    /// <param name="input">The bytes to search.</param>
    /// <param name="limit">The most bytes to hold.</param>
    /// <param name="bufferCapacity">How many bytes one read asks for.</param>
    /// <exception cref="WholeTextTooLargeException">There are more.</exception>
    public static ReadOnlyMemory<byte> ReadAll(Stream input, int limit, int bufferCapacity)
    {
        using MemoryStream held = new();
        byte[] buffer = new byte[bufferCapacity];
        int read;
        while ((read = input.Read(buffer)) > 0)
        {
            if (held.Length + read > limit)
            {
                throw new WholeTextTooLargeException(limit);
            }

            held.Write(buffer, 0, read);
        }

        return held.GetBuffer().AsMemory(0, (int)held.Length);
    }

    /// <summary>The byte at which a character starts. Calls must ask for later and later characters, so that all of them together read the text once.</summary>
    /// <param name="character">The character's position, or the text's length.</param>
    public int ByteOffset(int character)
    {
        if (Length == Bytes.Length)
        {
            return character;
        }

        ReadOnlySpan<byte> bytes = Bytes.Span;
        while (mappedCharacter < character)
        {
            OperationStatus status = Rune.DecodeFromUtf8(bytes[mappedByte..], out Rune rune, out int length);
            mappedCharacter += status == OperationStatus.Done ? rune.Utf16SequenceLength : 1;
            mappedByte += length;
        }

        return mappedByte;
    }

    /// <summary>The lines that hold a match, with their terminators.</summary>
    /// <param name="start">Where the match starts.</param>
    /// <param name="end">Where it ends.</param>
    public TextSpan LinesOf(int start, int end)
    {
        int lineStart = Characters.AsSpan(0, start).LastIndexOf(terminator) + 1;
        return new TextSpan(lineStart, end > lineStart && Characters[end - 1] == terminator ? end : LineEnd(end));
    }

    /// <summary>The lines from one line's start up to another's, with their terminators.</summary>
    /// <param name="span">What to split.</param>
    public IEnumerable<TextSpan> SplitLines(TextSpan span)
    {
        int start = span.Start;
        while (start < span.End)
        {
            int end = Math.Min(LineEnd(start), span.End);
            yield return new TextSpan(start, end);
            start = end;
        }
    }

    /// <summary>Where the last lines before a line's start begin.</summary>
    /// <param name="span">The lines to look at, which end where that line starts.</param>
    /// <param name="count">How many lines are wanted; one at least.</param>
    public int StartOfLastLines(TextSpan span, int count)
    {
        int start = span.End;
        while (count > 0 && start > span.Start)
        {
            start = span.Start + Characters.AsSpan(span.Start, start - 1 - span.Start).LastIndexOf(terminator) + 1;
            count--;
        }

        return start;
    }

    /// <summary>A line's text without its terminator.</summary>
    /// <param name="line">The line.</param>
    public SearchedText TextOf(TextSpan line) =>
        Searched with { Characters = Characters[line.Start..(Characters[line.End - 1] == terminator ? line.End - 1 : line.End)] };

    /// <summary>How many lines end between two positions.</summary>
    /// <param name="start">The first position.</param>
    /// <param name="end">The last one.</param>
    public int CountLineEnds(int start, int end) => Characters.AsSpan(start, end - start).Count(terminator);

    private string Characters => Searched.Characters;

    private int LineEnd(int position)
    {
        int found = Characters.IndexOf(terminator, position);
        return found < 0 ? Length : found + 1;
    }
}
