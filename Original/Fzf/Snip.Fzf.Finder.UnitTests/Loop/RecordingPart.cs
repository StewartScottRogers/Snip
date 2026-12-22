using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Terminal.Model;

[assembly: FzfFinderPart<RecordingPart>]

namespace Snip.Fzf.Finder.Loop;

/// <summary>A part that gives a test the session and notes what the loop calls it for.</summary>
internal sealed class RecordingPart : FzfFinderPart
{
    public FzfFinderSession Session { get; private set; } = null!;

    public int? ExitCode { get; private set; }

    public int Stops { get; private set; }

    public TerminalSize? SizeWhenShown { get; private set; }

    public int Rounds { get; private set; }

    /// <summary>Gets or sets what the part does with F5, which it takes from the finder.</summary>
    public Func<CancellationToken, ValueTask> OnF5 { get; set; } = _ => ValueTask.CompletedTask;

    public override void Attach(FzfFinderSession session) => Session = session;

    public override void Show() => SizeWhenShown = Session.Display.Size;

    public override async ValueTask<bool> HandleAsync(FzfTerminalEvent terminalEvent, CancellationToken cancellationToken)
    {
        if (terminalEvent is not FzfKeyEvent { Key: FzfKey.F5 })
        {
            return false;
        }

        await OnF5(cancellationToken);
        return true;
    }

    public override ValueTask AfterRoundAsync(CancellationToken cancellationToken)
    {
        Rounds++;
        return ValueTask.CompletedTask;
    }

    public override void Paint(ScreenFrame frame, FzfScreenLayout layout) =>
        frame.Put(0, frame.Size.Columns - 1, new ScreenCell("P", 1, CellStyle.Default));

    public override ValueTask StopAsync()
    {
        Stops++;
        return ValueTask.CompletedTask;
    }

    public override ValueTask EndAsync(int exitCode)
    {
        ExitCode = exitCode;
        return ValueTask.CompletedTask;
    }
}
