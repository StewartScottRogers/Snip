using Snip.Fzf.Actions.Mouse;
using Snip.Fzf.Actions.Preview;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Preview;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Terminal.Model;

[assembly: FzfFinderPart<FzfPreviewPart>]

namespace Snip.Fzf.Finder.Preview;

/// <summary>
/// The finder's preview: makes the one <see cref="FzfPreviewWindow"/> the preview actions change, runs its command when the
/// cursor, the marks or the results change, draws its output, and ends the command with the finder.
/// </summary>
internal sealed class FzfPreviewPart : FzfFinderPart
{
    private FzfFinderSession session = null!;
    private FzfPreviewRunner runner = null!;
    private FzfPreviewPane pane = null!;
    private FzfPreviewTrigger trigger = null!;

    private FzfPreviewWindow Window => pane.Window;

    /// <inheritdoc/>
    public override void Attach(FzfFinderSession session)
    {
        this.session = session;
        pane = new FzfPreviewPane(session);
        runner = new FzfPreviewRunner(session, pane);
        trigger = new FzfPreviewTrigger(session);
        FzfPreviewWindowSettings settings = new(
            FzfInteractiveOptions.ValueOf(session.Options, "preview", "no-preview") ?? string.Empty,
            session.Display.Look.Layout.Preview,
            FzfPreviewWindowSpec.DefaultBorderFrom(session.Options, session.Request.IsWindows ? FzfBorderStyles.WindowsDefault : FzfBorderStyles.UnixDefault));
        pane.Window = new FzfPreviewWindow(settings, pane, runner, session.Services.Get<FzfPlaceholderExpander>(), session.Services.Get<IFzfPlaceholderState>());
        session.Services.Provide(Window);
        session.Services.Provide<IFzfPreviewWindowSwitch>(Window);
        session.Services.Provide<IFzfMousePreview>(Window);
        session.Services.Provide(pane);
    }

    /// <summary>Places the window before <c>start</c> is raised; as in fzf, no command runs until there are results.</summary>
    public override void Show()
    {
        Window.LayOutAgain();
        runner.DropWaiting();
    }

    /// <inheritdoc/>
    public override ValueTask AfterRoundAsync(CancellationToken cancellationToken)
    {
        if (pane.IsLayoutStale)
        {
            Window.LayOutAgain();
            pane.RedrawPreview();
        }

        if (trigger.IsPulled(Window.Command))
        {
            Window.Refresh();
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public override void Paint(ScreenFrame frame, FzfScreenLayout layout)
    {
        pane.Paint(frame, layout);
        runner.Open();
    }

    /// <inheritdoc/>
    public override ValueTask StopAsync() => runner.StopAsync();
}
