using Snip.Fzf.Actions.Display;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Settings;
using Snip.Fzf.Options.Typed.Binding;

[assembly: FzfFinderPart<FzfScreenPart>]

namespace Snip.Fzf.Finder.Settings;

/// <summary>
/// The terminal's screen for <c>clear-screen</c>, <c>bell</c> and <c>toggle-zoom</c>. The actions only note what they want; it is
/// written once their round ends, since the terminal is written to asynchronously.
/// </summary>
internal sealed class FzfScreenPart : FzfFinderPart, IFzfScreen
{
    private FzfFinderSession session = null!;
    private int bells;

    /// <inheritdoc/>
    public bool IsFullScreen => session.Display.Look.Layout.IsFullscreen;

    /// <inheritdoc/>
    public bool IsZoomed
    {
        get => session.Display.IsZoomed;
        set => session.Display.IsZoomed = value;
    }

    /// <inheritdoc/>
    public override void Attach(FzfFinderSession session)
    {
        this.session = session;
        session.Services.Provide<IFzfScreen>(this);
    }

    /// <summary>Does nothing: only fzf's own <c>--tmux</c> pop-up tells it that it runs in a floating pane, and snip opens none.</summary>
    public void ToggleFloatingPaneZoom()
    {
    }

    /// <inheritdoc/>
    public void ClearAndRedraw()
    {
        session.Screen.Invalidate();
        session.Display.IsDrawPending = true;
    }

    /// <inheritdoc/>
    public void RingBell() => bells++;

    /// <inheritdoc/>
    public override async ValueTask AfterRoundAsync(CancellationToken cancellationToken)
    {
        if (bells > 0)
        {
            byte[] rings = [.. Enumerable.Repeat((byte)'\a', bells)];
            bells = 0;
            await session.Request.Terminal.WriteAsync(rings, cancellationToken);
        }

        if (session.Display.IsZoomed != session.Screen.IsZoomed)
        {
            await session.Screen.ZoomAsync(session.Display.IsZoomed, cancellationToken);
            session.Display.Fit(session.Request.Terminal.Size);
            session.Work.Post(token => session.Rounds.RaiseAsync([FzfTriggerEvents.Resize], token));
        }
    }
}
