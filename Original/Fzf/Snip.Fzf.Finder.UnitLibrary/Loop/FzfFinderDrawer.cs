using Snip.Fzf.Render.Sections;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// Draws the screen when something on it changed. As in fzf 0.76.0, the first screen waits until every candidate is read, but
/// no longer than 20 ms (100 ms with <c>--tac</c>), so a short list does not flash empty; after that each batch of steps is
/// drawn at once, and the spinner turns every 100 ms while candidates are read (measured under <c>script</c>, 2026-12-21).
/// </summary>
internal sealed class FzfFinderDrawer : IDisposable
{
    private static readonly TimeSpan LongestFirstWait = TimeSpan.FromMilliseconds(20);
    private static readonly TimeSpan LongestFirstWaitReversed = TimeSpan.FromMilliseconds(100);

    /// <summary>fzf's <c>progressMinDuration</c>: a shorter <c>wait</c> shows nothing, so quick searches do not flicker.</summary>
    private static readonly TimeSpan ShortestShownWait = TimeSpan.FromMilliseconds(200);

    private readonly FzfFinderSession session;
    private readonly FzfFinderViewBuilder views;
    private readonly FzfFinderComposer composer;
    private readonly FzfFinderTimer firstWait;
    private readonly FzfFinderTimer spinner;
    private readonly FzfFinderTimer longWait;
    private bool isWaitLong;
    private bool isShowing;

    /// <summary>Creates a drawer that has drawn nothing.</summary>
    /// <param name="session">The finder's state.</param>
    public FzfFinderDrawer(FzfFinderSession session)
    {
        this.session = session;
        views = new FzfFinderViewBuilder(session);
        composer = new FzfFinderComposer(session.Request.TimeProvider);
        firstWait = new FzfFinderTimer(session.Work, session.Request.TimeProvider, _ => BeginShowing());
        spinner = new FzfFinderTimer(session.Work, session.Request.TimeProvider, _ => TurnSpinner());
        longWait = new FzfFinderTimer(session.Work, session.Request.TimeProvider, _ => ShowWait());
    }

    /// <summary>Draws the screen if it changed and is shown.</summary>
    /// <param name="cancellationToken">Cancels the writing.</param>
    /// <returns>A task that ends when the screen is drawn.</returns>
    public async ValueTask DrawAsync(CancellationToken cancellationToken)
    {
        await LeaveZoomAsync(cancellationToken);
        if (!session.Screen.IsStarted || !IsShowing() || !session.Display.IsDrawPending)
        {
            return;
        }

        session.Display.IsDrawPending = false;
        FollowWait();
        FzfFinderView view = views.Build(session.Display.QueryScroll, isWaitLong);
        view = view with { Info = await session.Display.DescribeInfo(view.Info, cancellationToken) };
        FzfFinderPicture picture = composer.Compose(session.Display.Size, session.Display.Layout, session.Display.Look, view);
        session.Display.QueryScroll = picture.QueryScroll;
        foreach (FzfFinderPart part in session.Request.Parts)
        {
            part.Paint(picture.Frame, session.Display.Layout);
        }

        await session.Screen.DrawAsync(picture.Frame, picture.Cursor, cancellationToken);
        if (session.Candidates.IsReading)
        {
            spinner.StartOnce(FzfInfoPainter.SpinnerInterval);
        }
    }

    /// <summary>Stops the timers.</summary>
    public void Dispose()
    {
        firstWait.Dispose();
        spinner.Dispose();
        longWait.Dispose();
    }

    // The last screen goes on the finder's own lines, where --no-clear leaves it.
    private async ValueTask LeaveZoomAsync(CancellationToken cancellationToken)
    {
        if (session.Ending.IsRequested && session.Screen.IsZoomed)
        {
            session.Display.IsZoomed = false;
            session.Display.Fit(session.Request.Terminal.Size);
            await session.Screen.ZoomAsync(false, cancellationToken);
        }
    }

    private bool IsShowing()
    {
        isShowing |= !session.Candidates.IsReading;
        if (!isShowing && !firstWait.IsRunning)
        {
            firstWait.StartOnce(session.Options.Tac ? LongestFirstWaitReversed : LongestFirstWait);
        }

        return isShowing;
    }

    private void FollowWait()
    {
        if (!session.Dispatcher.IsWaitingForSearch)
        {
            longWait.Stop();
            isWaitLong = false;
        }
        else if (!isWaitLong && !longWait.IsRunning)
        {
            longWait.StartOnce(ShortestShownWait);
        }
    }

    private ValueTask ShowWait()
    {
        isWaitLong = true;
        session.Display.IsDrawPending = true;
        return ValueTask.CompletedTask;
    }

    private ValueTask BeginShowing()
    {
        isShowing = true;
        return ValueTask.CompletedTask;
    }

    private ValueTask TurnSpinner()
    {
        session.Display.IsDrawPending = true;
        return ValueTask.CompletedTask;
    }
}
