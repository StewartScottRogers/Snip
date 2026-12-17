namespace Snip.Bat.Paging.Ranges;

/// <summary>
/// Walks an input's lines against <c>-r</c>'s ranges, translated from bat 0.27.0's
/// <c>Controller::print_file_ranges</c> (<c>src/controller.rs</c>): it reads ahead as many lines as the largest
/// bound counted from the end needs, numbers the lines, and stops at the first line past every range.
/// </summary>
public static class LineRangeWalker
{
    /// <summary>
    /// The lines to hand to the printer, in order, up to the first line past every range.
    /// </summary>
    /// <typeparam name="TLine">The line's representation.</typeparam>
    /// <param name="lines">The input's lines, each with its terminator.</param>
    /// <param name="ranges">The ranges <c>-r</c> selects.</param>
    /// <param name="snip">Whether <c>--style</c> includes <c>snip</c>, which marks where each new range starts.</param>
    /// <param name="takesNoNumber">
    /// For <c>-b</c> (<c>--number-nonblank</c>): which lines do not advance the line number; <see langword="null"/>
    /// when every line does.
    /// </param>
    /// <returns>The walked lines.</returns>
    public static IEnumerable<WalkedLine<TLine>> Walk<TLine>(
        IEnumerable<TLine> lines,
        LineRanges ranges,
        bool snip,
        Func<TLine, bool>? takesNoNumber = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(ranges);
        return WalkLines(lines, ranges, snip, takesNoNumber ?? (_ => false));
    }

    private static IEnumerable<WalkedLine<TLine>> WalkLines<TLine>(
        IEnumerable<TLine> lines,
        LineRanges ranges,
        bool snip,
        Func<TLine, bool> takesNoNumber)
    {
        ulong bufferSize = unchecked(ranges.LargestOffsetFromEnd + 1);
        ReadAhead<TLine> buffer = new(lines.GetEnumerator(), takesNoNumber);
        bool firstRange = true;
        bool midRange = false;
        while (buffer.TryFill(bufferSize, out TLine line, out ulong number, out MaxBufferedLineNumber maxBuffered))
        {
            RangeCheckResult result = ranges.Check(number, maxBuffered);
            if (result == RangeCheckResult.AfterLastRange)
            {
                yield break;
            }

            bool inRange = result == RangeCheckResult.InRange;
            bool startsNewRange = inRange && snip && !firstRange && !midRange;
            firstRange &= !(inRange && snip);
            midRange = inRange && (snip || midRange);
            yield return new WalkedLine<TLine>(line, number, !inRange, startsNewRange, maxBuffered);
        }
    }

    private sealed class ReadAhead<TLine>(IEnumerator<TLine> source, Func<TLine, bool> takesNoNumber)
    {
        private readonly Queue<(TLine Line, ulong Number)> buffered = new();
        private ulong nextNumber = 1;
        private ulong lastBufferedNumber;
        private bool reachedEnd;

        public bool TryFill(ulong size, out TLine line, out ulong number, out MaxBufferedLineNumber maxBuffered)
        {
            do
            {
                ReadOne();
            }
            while (!reachedEnd && (ulong)buffered.Count < size);

            bool any = buffered.TryDequeue(out (TLine Line, ulong Number) next);
            (line, number) = next;
            maxBuffered = buffered.Count > 0
                ? new MaxBufferedLineNumber(lastBufferedNumber, reachedEnd)
                : new MaxBufferedLineNumber(number, true);
            return any;
        }

        private void ReadOne()
        {
            if (reachedEnd)
            {
                return;
            }

            reachedEnd = !source.MoveNext();
            if (reachedEnd)
            {
                source.Dispose();
                return;
            }

            buffered.Enqueue((source.Current, nextNumber));
            lastBufferedNumber = nextNumber;
            nextNumber += takesNoNumber(source.Current) ? 0UL : 1UL;
        }
    }
}
