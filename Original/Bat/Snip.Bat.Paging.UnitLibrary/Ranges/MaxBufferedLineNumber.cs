namespace Snip.Bat.Paging.Ranges;

/// <summary>
/// The highest line number bat has read ahead when it checks a line against the ranges, as bat 0.27.0's
/// <c>MaxBufferedLineNumber</c>: final once the end of the input is reached, tentative before it.
/// </summary>
/// <param name="Value">The highest line number read so far.</param>
/// <param name="IsFinal">Whether <paramref name="Value"/> is the input's last line.</param>
public readonly record struct MaxBufferedLineNumber(ulong Value, bool IsFinal);
