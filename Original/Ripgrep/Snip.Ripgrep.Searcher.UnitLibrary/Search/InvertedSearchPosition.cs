using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>
/// Where ripgrep's searcher is while it looks for the lines without a match (<c>-v</c>) through whole buffers: it finds the next matching
/// line first, moves past it, and only then reports the lines before it.
/// </summary>
/// <param name="matcher">Selects lines.</param>
/// <param name="lines">The lines read.</param>
/// <param name="terminator">What ends a line.</param>
/// <param name="mappedLength">How many bytes are searched, when ripgrep maps the file and so has all of it in one buffer; otherwise null.</param>
internal sealed class InvertedSearchPosition(RipgrepMatcher matcher, LineReader lines, LineTerminator terminator, long? mappedLength)
{
    private long lineStart;
    private long? lastSelectedEnd;
    private bool isPastLimit;
    private bool mayMovePastMatch;

    private long BufferEnd => mappedLength ?? lines.LinesEnd;

    /// <summary>Whether the buffer holds more after a line. A memory-mapped file is one buffer.</summary>
    /// <param name="line">The line.</param>
    internal bool IsFollowedInBuffer(ReadLine line) => line.End < BufferEnd;

    /// <summary>Takes a line before <c>-m</c>'s limit is reached.</summary>
    /// <param name="line">The line.</param>
    internal void TakeLine(ReadLine line) => lineStart = line.ByteOffset;

    /// <summary>Tells that the line taken last was the last one <c>-m</c> allows.</summary>
    internal void ReachLimit()
    {
        isPastLimit = true;
        mayMovePastMatch = true;
    }

    /// <summary>Takes a line of context after the limit. ripgrep goes back to the end of one it would have selected.</summary>
    /// <param name="line">The line.</param>
    /// <param name="isSelected">Whether it has no match.</param>
    internal void TakeLineAfterLimit(ReadLine line, bool isSelected)
    {
        lineStart = line.End;
        if (isSelected)
        {
            lastSelectedEnd = line.End;
        }
        else if (mayMovePastMatch && line.End < BufferEnd)
        {
            EndBuffer();
        }
    }

    /// <summary>Tells that every line of the buffer was taken. From then on ripgrep is at the end of each buffer when it takes its lines.</summary>
    internal void EndBuffer()
    {
        mayMovePastMatch = false;
        lastSelectedEnd = null;
    }

    /// <summary>The position when the search ends at the line taken last.</summary>
    internal long Locate()
    {
        if (!isPastLimit)
        {
            return LinesFromHere().SkipWhile(IsMatch).SkipWhile(line => !IsMatch(line)).FirstOrDefault()?.End ?? BufferEnd;
        }

        return lastSelectedEnd is long selectedEnd && !MovesPastMatch() ? selectedEnd : BufferEnd;
    }

    // In the buffer where the limit is reached, ripgrep goes on to the end once it has passed a matching line.
    private bool MovesPastMatch() => mayMovePastMatch && LinesFromHere().FirstOrDefault(IsMatch) is ReadLine match && match.End < BufferEnd;

    private IEnumerable<ReadLine> LinesFromHere()
    {
        foreach (ReadLine line in lines.Lines.Where(line => line.ByteOffset >= lineStart))
        {
            yield return line;
        }

        while (mappedLength is not null && lines.Fill(long.MaxValue))
        {
            foreach (ReadLine line in lines.Lines)
            {
                yield return line;
            }
        }
    }

    private bool IsMatch(ReadLine line) => !matcher.SelectsLine(LineText.Of(line, matcher, terminator, testsOneByOne: false));
}
