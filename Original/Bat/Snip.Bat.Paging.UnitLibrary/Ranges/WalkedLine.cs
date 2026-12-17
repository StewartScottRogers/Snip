namespace Snip.Bat.Paging.Ranges;

/// <summary>
/// One line as <see cref="LineRangeWalker"/> hands it to a printer, with what bat 0.27.0's controller passes to
/// <c>print_line</c>.
/// </summary>
/// <typeparam name="TLine">The line's representation.</typeparam>
/// <param name="Line">The line.</param>
/// <param name="Number">The line's number.</param>
/// <param name="IsOutOfRange">
/// Whether the line is before or between the ranges: bat still passes it to the printer (so the highlighter keeps
/// its state, and the plain printer counts it for <c>-s</c>) but does not print it.
/// </param>
/// <param name="StartsNewRange">
/// Whether <c>--style=snip</c> draws its snip line before this line: an in-range line that follows out-of-range
/// lines after the first range.
/// </param>
/// <param name="MaxBuffered">The highest line number read ahead when this line was checked.</param>
public readonly record struct WalkedLine<TLine>(
    TLine Line,
    ulong Number,
    bool IsOutOfRange,
    bool StartsNewRange,
    MaxBufferedLineNumber MaxBuffered);
