namespace Snip.Mcp;

/// <summary>
/// Counts what one tool call's command writes to standard output and standard error together, and stops the command once
/// that is more than the call may return (ADR-0348). Any thread may count.
/// </summary>
/// <param name="maximumLength">The most UTF-16 characters the two streams may hold together.</param>
/// <param name="stop">Cancelled when the limit is passed, for the parts of the command that are not writing.</param>
internal sealed class OutputLimit(int maximumLength, CancellationTokenSource stop)
{
    // Only ever grows, also by what was refused, so that a limit once passed stays passed.
    private long _length;

    /// <summary>Gets a value indicating whether the command tried to write more than the limit.</summary>
    public bool IsPassed => Interlocked.Read(ref _length) > maximumLength;

    /// <summary>Counts characters about to be kept.</summary>
    /// <param name="length">How many.</param>
    /// <exception cref="OutputLimitPassedException">They, or characters counted earlier, pass the limit. They must not be kept.</exception>
    public void Count(int length)
    {
        long total = Interlocked.Add(ref _length, length);
        if (total <= maximumLength)
        {
            return;
        }

        if (total - length <= maximumLength)
        {
            // Not awaited: what the command registered on the token may wait for the very thread that is writing.
            _ = stop.CancelAsync();
        }

        throw new OutputLimitPassedException();
    }
}
