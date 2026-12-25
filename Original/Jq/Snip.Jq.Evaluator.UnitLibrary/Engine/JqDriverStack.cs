namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// One evaluation: the drivers at work, each awaiting an output of the one above it, on a stack kept on the heap, so jq
/// recursion of any shape grows the heap and never the thread's stack. It counts the generators alive in all of them and
/// stops an evaluation that has too many, as jq-1.8.2 stops when its stack cannot grow.
/// </summary>
/// <param name="generatorLimit">The most generators alive at once.</param>
/// <param name="cancellation">Stops the evaluation at its next step.</param>
internal sealed class JqDriverStack(int generatorLimit, CancellationToken cancellation = default)
{
    // The driver at work, and those awaiting it, the nearest on top.
    private JqDriver? current;
    private readonly Stack<JqDriver> awaiting = new();

    // The drivers a jq error is being offered to, each with the index of its top generator's next source.
    private readonly Stack<(JqDriver Driver, bool IsDownstream, int NextSource)> offers = new();
    private int generators;

    /// <summary>Runs a driver until it has a result, and every driver it awaits on the way.</summary>
    /// <param name="root">The driver.</param>
    /// <exception cref="JqError">No generator recovered from a jq error.</exception>
    /// <exception cref="JqStackExhausted">More generators than the limit were alive.</exception>
    public void Run(JqDriver root)
    {
        root.Enter(this);
        current = root;
        while (current is not null)
        {
            try
            {
                RunCurrentUntilNoneAwaits();
            }
            catch (JqError error)
            {
                if (!RecoversInCurrentOrBeneath(error))
                {
                    throw;
                }
            }
        }
    }

    /// <summary>Stops the evaluation once it is cancelled. Every step of every driver asks, so a program without end stops too.</summary>
    /// <exception cref="OperationCanceledException">The evaluation was cancelled. It is not a <see cref="JqError"/>, so no generator recovers from it.</exception>
    public void ThrowIfCancelled() => cancellation.ThrowIfCancellationRequested();

    /// <summary>Counts a generator put on a driver.</summary>
    public void CountIn()
    {
        generators++;
        if (generators > generatorLimit)
        {
            throw new JqStackExhausted();
        }
    }

    /// <summary>Counts a generator taken off a driver.</summary>
    public void CountOut() => generators--;

    /// <summary>
    /// Offers a jq error to a driver's generators from the top down, and to the sources of each before the generator
    /// itself, since what raised the error consumed their outputs. Those that do not recover it are dropped.
    /// </summary>
    /// <param name="driver">The driver.</param>
    /// <param name="error">The error.</param>
    /// <returns>Whether one recovered it, so that the driver goes on from there.</returns>
    public bool Recovers(JqDriver driver, JqError error)
    {
        offers.Push((driver, false, 0));
        while (offers.TryPop(out (JqDriver Driver, bool IsDownstream, int NextSource) offer))
        {
            if (!offer.Driver.IsDone && OfferToTop(offer.Driver, error, offer.IsDownstream, offer.NextSource))
            {
                ResumeConsumers();
                return true;
            }
        }

        return false;
    }

    private void RunCurrentUntilNoneAwaits()
    {
        while (current is not null)
        {
            JqDriver? source = current.Run(this);
            if (source is null)
            {
                LeaveCurrent();
                continue;
            }

            source.Enter(this);
            awaiting.Push(current);
            current = source;
        }
    }

    // An error no generator of a driver recovers is raised in the generator that awaits it.
    private bool RecoversInCurrentOrBeneath(JqError error)
    {
        while (current is not null)
        {
            if (Recovers(current, error))
            {
                return true;
            }

            LeaveCurrent();
        }

        return false;
    }

    private void LeaveCurrent() => current = awaiting.Count > 0 ? awaiting.Pop() : null;

    // Either recovers, or leaves on the offers what is offered the error next.
    private bool OfferToTop(JqDriver driver, JqError error, bool isDownstream, int nextSource)
    {
        if (driver.SourceOfTop(nextSource) is JqDriver source)
        {
            offers.Push((driver, isDownstream, nextSource + 1));
            offers.Push((source, true, 0));
            return false;
        }

        if (driver.TopRecovers(error, isDownstream))
        {
            return true;
        }

        driver.DropTop(this);
        offers.Push((driver, isDownstream, 0));
        return false;
    }

    // The source that recovered is the one each generator beneath it last had offered.
    private void ResumeConsumers()
    {
        while (offers.TryPop(out (JqDriver Driver, bool IsDownstream, int NextSource) consumer))
        {
            consumer.Driver.ResumeTopAt(consumer.NextSource - 1);
        }
    }
}
