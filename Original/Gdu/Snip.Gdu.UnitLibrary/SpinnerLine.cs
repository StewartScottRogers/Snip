namespace Snip.Gdu;

/// <summary>
/// A line at the terminal that is written again ten times a second while work runs, each time after what blanks it, with the next
/// frame of a spinner. The work never waits for it, and it is never written once the work is over.
/// </summary>
/// <param name="clock">Tells when to write it.</param>
/// <param name="output">The terminal.</param>
/// <param name="frames">The spinner's frames, a character each.</param>
/// <param name="blank">What gdu writes to blank the line; the cursor may be left at its end.</param>
/// <param name="text">Makes the text after the spinner.</param>
internal sealed class SpinnerLine(TimeProvider clock, TextWriter output, string frames, string blank, Func<string> text)
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);

    private int nextFrame;

    /// <summary>Gets a value indicating whether the line was written, so that it may still be on the screen. Not to be asked while the work runs.</summary>
    public bool IsWritten { get; private set; }

    /// <summary>Runs the work, writing the line every tenth of a second until it ends, however it ends.</summary>
    /// <typeparam name="T">What the work gives.</typeparam>
    /// <param name="work">The work.</param>
    /// <returns>What the work gave.</returns>
    public T SpinWhile<T>(Func<T> work)
    {
        using PeriodicTimer timer = new(Interval, clock);
        Task writing = WriteAtEachTickAsync(timer);
        try
        {
            return work();
        }
        finally
        {
            // The command is synchronous, and the writing ends as soon as the timer has, so waiting for it here cannot deadlock.
            timer.Dispose();
            writing.GetAwaiter().GetResult();
        }
    }

    /// <summary>Writes the line in one piece, so that nothing is left of it half written.</summary>
    public void Write()
    {
        output.Write($"{blank}\r {frames[nextFrame]} {text()}");
        output.Flush();
        IsWritten = true;
        nextFrame = (nextFrame + 1) % frames.Length;
    }

    private async Task WriteAtEachTickAsync(PeriodicTimer timer)
    {
        while (await timer.WaitForNextTickAsync().ConfigureAwait(false))
        {
            Write();
        }
    }
}
